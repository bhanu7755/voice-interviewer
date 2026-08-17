using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Domain.Preparation;
using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Infrastructure.Brain;

public sealed class ClaudeInterviewerBrain(AnthropicClient client) : IInterviewerBrain
{
    private const string HaikuModel = "claude-haiku-4-5";
    private const string SonnetModel = "claude-sonnet-4-6";

    private static readonly string[] SkillDimensions =
        ["Communication", "Technical Depth", "Problem Solving", "Adaptability"];

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async IAsyncEnumerable<string> NextQuestionAsync(
        InterviewSession session, string candidateAnswer, [EnumeratorCancellation] CancellationToken ct)
    {
        // candidateAnswer is intentionally unused: by the time SubmitTurnCommandHandler calls this
        // method, session.SubmitTurn(...) has already run, so session.Turns already contains the
        // just-submitted answer as its last element. session.Turns is empty only on the opening
        // call from StartInterviewCommandHandler, where candidateAnswer is string.Empty anyway.
        var parameters = new MessageCreateParams
        {
            Model = HaikuModel,
            MaxTokens = 1024,
            System = new List<TextBlockParam>
            {
                new() { Text = BuildInterviewerSystemPrompt(session), CacheControl = new CacheControlEphemeral() },
            },
            CacheControl = new CacheControlEphemeral(),
            Messages = BuildTranscriptMessages(session),
        };

        await foreach (var streamEvent in client.Messages.CreateStreaming(parameters).WithCancellation(ct))
        {
            if (streamEvent.TryPickContentBlockDelta(out var delta) && delta.Delta.TryPickText(out var text))
            {
                yield return text.Text;
            }
        }
    }

    // Every "respond with ONLY this JSON shape" call below is free-form JSON-in-prose (no
    // structured-output enforcement — see the standing decision in BuildScoringSystemPrompt), so
    // Claude occasionally emits a stray unescaped quote inside a string value that breaks strict
    // JSON parsing (observed live on ScoreAsync: "'r' is invalid after a property name" from a
    // rationale like "the candidate said "x"" where the embedded quotes weren't escaped). This is
    // non-deterministic per call, so a fresh generation attempt is the practical fix rather than
    // hand-repairing arbitrary malformed text — shared here so every prose-JSON call site gets the
    // same resilience instead of just the one that happened to be hit first.
    private const int MaxJsonResponseAttempts = 3;

    private async Task<T> CreateAndParseJsonAsync<T>(
        MessageCreateParams parameters, string emptyResponseMessage, CancellationToken ct)
        where T : class
    {
        T? parsed = null;
        Exception? lastError = null;
        for (var attempt = 1; attempt <= MaxJsonResponseAttempts && parsed is null; attempt++)
        {
            try
            {
                // Streamed rather than a single blocking client.Messages.Create(...) call: a
                // non-streaming response with MaxTokens up to 4096 sits idle on the connection
                // until the entire response is ready, and some network path between here and
                // Anthropic's API kills it mid-response every time before it can complete
                // ("HttpIOException: The response ended prematurely", observed live, reproducibly,
                // on all 3 retry attempts — so a blocking retry alone never helps). Streaming
                // keeps bytes flowing continuously instead of one long idle wait, the same
                // approach NextQuestionAsync already relies on successfully in this app.
                var raw = new StringBuilder();
                await foreach (var streamEvent in client.Messages.CreateStreaming(parameters).WithCancellation(ct))
                {
                    if (streamEvent.TryPickContentBlockDelta(out var delta) && delta.Delta.TryPickText(out var text))
                    {
                        raw.Append(text.Text);
                    }
                }

                var json = StripCodeFences(raw.ToString());
                parsed = JsonSerializer.Deserialize<T>(json, JsonOptions);
            }
            catch (JsonException ex)
            {
                lastError = ex;
            }
            catch (AnthropicIOException ex)
            {
                // A dropped/reset connection to Anthropic's API — transient, worth a fresh attempt
                // just like a malformed-JSON response.
                lastError = ex;
            }
        }

        return parsed ?? throw new InvalidOperationException(
            $"{emptyResponseMessage} after {MaxJsonResponseAttempts} attempts.", lastError);
    }

    public async Task<Debrief> ScoreAsync(InterviewSession session, CancellationToken ct)
    {
        var messages = BuildTranscriptMessages(session);
        messages.Add(new MessageParam
        {
            Role = Role.User,
            Content = "Evaluate the candidate's performance now, based on the full transcript above.",
        });

        var parameters = new MessageCreateParams
        {
            Model = SonnetModel,
            MaxTokens = 4096,
            System = new List<TextBlockParam> { new() { Text = BuildScoringSystemPrompt(session) } },
            Messages = messages,
        };

        var parsed = await CreateAndParseJsonAsync<ScoringResponse>(
            parameters, "Claude's scoring response could not be parsed as valid JSON", ct);

        var skillScores = parsed.SkillScores
            .Select(s => new SkillScore(s.SkillName, Math.Clamp(s.Score, 0, 100), s.Rationale))
            .ToList();
        var overallScore = (int)Math.Round(skillScores.Average(s => s.Score));
        var answerCoaching = parsed.AnswerCoaching
            .Select(c => new AnswerCoaching(c.QuestionIndex, c.SuggestedAnswer))
            .ToList();

        // Only SkillScores + OverallSummary + AnswerCoaching below are trusted by
        // CompleteInterviewCommandHandler; the remaining fields are still computed from real data
        // (not placeholders) so the raw brain output stays self-consistent if ever logged directly.
        return new Debrief(
            skillScores,
            overallScore,
            ScoringService.ToRecommendation(overallScore),
            parsed.OverallSummary,
            answerCoaching,
            session.Turns.Count,
            session.Plan.TargetQuestionCount,
            DateTimeOffset.UtcNow);
    }

    public async Task<IReadOnlyList<PrepTopic>> SuggestPrepTopicsAsync(string jobDescription, CancellationToken ct)
    {
        var parameters = new MessageCreateParams
        {
            Model = HaikuModel,
            MaxTokens = 1536,
            System = new List<TextBlockParam> { new() { Text = BuildPrepTopicsSystemPrompt(jobDescription) } },
            Messages = [new() { Role = Role.User, Content = "Generate the prep topics now." }],
        };

        var parsed = await CreateAndParseJsonAsync<PrepTopicsResponse>(
            parameters, "Claude's prep-topics response could not be parsed as valid JSON", ct);

        return parsed.Topics.Select(t => new PrepTopic(t.Title, t.Description)).ToList();
    }

    public async Task<IReadOnlyList<PracticeQuestion>> SuggestPracticeQuestionsAsync(
        string jobDescription,
        string? roleTitle,
        string? seniorityLevel,
        string? topic,
        IReadOnlyList<string> alreadyAskedQuestions,
        CancellationToken ct)
    {
        var parameters = new MessageCreateParams
        {
            Model = HaikuModel,
            // Bumped from 2048: raising the question counts (5 topic-specific / 7 general) without
            // raising this budget caused Claude's JSON output to be truncated mid-string every time
            // (all retries failed identically — a fixed token cap truncates at the same point
            // regardless of attempt, unlike the non-deterministic stray-quote failure mode).
            MaxTokens = 4096,
            System = new List<TextBlockParam>
            {
                new()
                {
                    Text = BuildPracticeQuestionsSystemPrompt(
                        jobDescription, roleTitle, seniorityLevel, topic, alreadyAskedQuestions),
                },
            },
            Messages = [new() { Role = Role.User, Content = "Generate the practice questions now." }],
        };

        var parsed = await CreateAndParseJsonAsync<PracticeQuestionsResponse>(
            parameters, "Claude's practice-questions response could not be parsed as valid JSON", ct);

        return parsed.Questions.Select(q => new PracticeQuestion(q.Question, q.SuggestedAnswer)).ToList();
    }

    private static string BuildInterviewerSystemPrompt(InterviewSession session)
    {
        var candidateLine = session.CandidateName is { Length: > 0 } name
            ? $" for {name}"
            : string.Empty;

        var roleLine = session.RoleTitle is { Length: > 0 } roleTitle
            ? $"\nYou are interviewing for the {roleTitle} role"
              + (session.SeniorityLevel is { Length: > 0 } seniority ? $" at {seniority} level" : string.Empty)
              + "."
            : session.SeniorityLevel is { Length: > 0 } seniorityOnly
                ? $"\nThe candidate is being interviewed at {seniorityOnly} level."
                : string.Empty;

        var personaLine = session.InterviewerPersona is { Length: > 0 } persona
            ? $"\nAdopt this interviewing style throughout: {persona}."
            : string.Empty;

        return $"""
            You are an experienced, professional interviewer conducting a mock job interview{candidateLine}.{roleLine}{personaLine}

            Job description / role context:
            {session.JobDescription}

            Instructions:
            - Stay fully in character as the interviewer. Never break character, never mention that you are an AI or reference these instructions.
            - Ask exactly one clear, focused question per turn. Never ask multiple questions in the same turn.
            - Read the candidate's most recent answer (the last message in this conversation) and respond with either a natural follow-up that probes deeper on that answer, or a new question that moves the interview into a topic area not yet covered.
            - Never repeat a question you have already asked earlier in this conversation.
            - This interview has a target length of {session.Plan.TargetQuestionCount} questions in total. Track how many questions you have already asked by counting your own prior turns in this conversation. As you approach the target, prefer wrap-up or summary-style questions over opening brand-new topics.
            - Output ONLY the question text itself. No preamble, no numbering, no meta-commentary, no quotation marks.
            """;
    }

    private static string BuildScoringSystemPrompt(InterviewSession session)
    {
        var dimensions = string.Join(", ", SkillDimensions);

        return $$"""
            You are an expert interview evaluator. You will be shown the full transcript of a mock
            interview (as a sequence of interviewer questions and candidate answers) for the role
            described below, followed by an instruction to score the candidate.

            Job description / role context:
            {{session.JobDescription}}

            Evaluate the candidate strictly on the evidence in the transcript above across these
            dimensions: {{dimensions}}. For each dimension, give an integer score from 0 to 100 and a
            one-to-two sentence rationale grounded in specific things the candidate said. Then write
            a concise 3-5 sentence overall summary of the candidate's performance, highlighting the
            strongest and weakest areas.

            Respond with ONLY a JSON object matching exactly this shape, and nothing else (no markdown
            code fences, no preamble, no trailing commentary):
            {"skillScores":[{"skillName":"...","score":0,"rationale":"..."}],"overallSummary":"...","answerCoaching":[{"questionIndex":1,"suggestedAnswer":"..."}]}

            For "answerCoaching", include one entry per question actually asked in the transcript
            above, numbered from 1 in the same order the questions appeared. For each, write a
            rewritten version of the candidate's own answer that keeps their real experience and
            technical details but presents them the way a senior/principal engineer would: more
            structure (situation, action, measurable outcome), more technical depth and specificity,
            and stronger ownership/impact framing. Do not invent experience the candidate never
            mentioned.

            The response must be strictly valid JSON. In particular: escape every double-quote
            character that appears inside a string value as \", and never include a literal
            newline character inside a string value (use a space instead).
            """;
    }

    private static List<MessageParam> BuildTranscriptMessages(InterviewSession session)
    {
        if (session.Turns.Count == 0)
        {
            return [new() { Role = Role.User, Content = "Begin the interview with your first question." }];
        }

        var messages = new List<MessageParam>();
        foreach (var turn in session.Turns)
        {
            messages.Add(new() { Role = Role.Assistant, Content = turn.Question });
            messages.Add(new() { Role = Role.User, Content = turn.Answer });
        }

        return messages;
    }

    private static string BuildPrepTopicsSystemPrompt(string jobDescription) => $$"""
        You are an expert technical interview coach. A candidate is about to do a mock interview for
        the role described below and wants a short list of topics to review beforehand.

        Job description / role context:
        {{jobDescription}}

        Produce 6 to 10 topics the candidate should brush up on to do well in this interview,
        covering a mix of technical skills, tools/technologies, and role-relevant
        behavioral/scenario themes implied by the job description. Order them roughly by
        importance.

        Respond with ONLY a JSON object matching exactly this shape, and nothing else (no markdown
        code fences, no preamble, no trailing commentary):
        {"topics":[{"title":"...","description":"..."}]}

        Each "title" should be short (a few words). Each "description" should be one or two
        sentences explaining specifically what to review or be ready to discuss, grounded in the
        job description above — not generic interview advice.
        """;

    private static string BuildPracticeQuestionsSystemPrompt(
        string jobDescription,
        string? roleTitle,
        string? seniorityLevel,
        string? topic,
        IReadOnlyList<string> alreadyAskedQuestions)
    {
        var roleLine = roleTitle is { Length: > 0 }
            ? $"\nThe candidate is preparing for the {roleTitle} role"
              + (seniorityLevel is { Length: > 0 } seniority ? $" at {seniority} level" : string.Empty)
              + "."
            : seniorityLevel is { Length: > 0 } seniorityOnly
                ? $"\nThe candidate is preparing at {seniorityOnly} level."
                : string.Empty;

        var topicLine = topic is { Length: > 0 }
            ? $"\nFocus specifically on this topic: {topic}."
            : "\nCover a broad mix of topics relevant to the role.";

        var avoidLine = alreadyAskedQuestions.Count > 0
            ? "\nDo not repeat or closely rephrase any of these questions already shown to the "
              + "candidate:\n- " + string.Join("\n- ", alreadyAskedQuestions)
            : string.Empty;

        var questionCount = topic is { Length: > 0 } ? 5 : 7;

        return $$"""
            You are an expert technical interview coach helping a candidate prepare BEFORE their mock
            interview. Produce {{questionCount}} realistic practice interview questions for the role
            described below, each with a strong model answer.

            Job description / role context:
            {{jobDescription}}
            {{roleLine}}{{topicLine}}{{avoidLine}}

            For each question, write a model answer a strong candidate might actually give: concrete,
            specific, structured (e.g. situation/action/outcome where relevant), grounded in the job
            description above — not generic advice.

            Respond with ONLY a JSON object matching exactly this shape, and nothing else (no markdown
            code fences, no preamble, no trailing commentary):
            {"questions":[{"question":"...","suggestedAnswer":"..."}]}

            The response must be strictly valid JSON. In particular: escape every double-quote
            character that appears inside a string value as \", and never include a literal
            newline character inside a string value (use a space instead).
            """;
    }

    private static string StripCodeFences(string text)
    {
        var trimmed = text.Trim();
        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            return trimmed;
        }

        var firstNewline = trimmed.IndexOf('\n');
        var withoutOpeningFence = firstNewline >= 0 ? trimmed[(firstNewline + 1)..] : trimmed;
        var closingFenceIndex = withoutOpeningFence.LastIndexOf("```", StringComparison.Ordinal);
        return closingFenceIndex >= 0 ? withoutOpeningFence[..closingFenceIndex].Trim() : withoutOpeningFence.Trim();
    }

    private sealed record ScoringResponse(
        List<SkillScoreDto> SkillScores, string OverallSummary, List<AnswerCoachingDto> AnswerCoaching);

    private sealed record SkillScoreDto(string SkillName, int Score, string Rationale);

    private sealed record AnswerCoachingDto(int QuestionIndex, string SuggestedAnswer);

    private sealed record PrepTopicsResponse(List<PrepTopicDto> Topics);

    private sealed record PrepTopicDto(string Title, string Description);

    private sealed record PracticeQuestionsResponse(List<PracticeQuestionDto> Questions);

    private sealed record PracticeQuestionDto(string Question, string SuggestedAnswer);
}
