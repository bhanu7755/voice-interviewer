using System.Runtime.CompilerServices;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Domain.Preparation;
using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Tests.Fakes;

public sealed class FakeInterviewerBrain : IInterviewerBrain
{
    private readonly Queue<string[]> _questionScripts = new();

    public List<string> CapturedAnswers { get; } = [];
    public Debrief? ScriptedDebrief { get; set; }
    public IReadOnlyList<PrepTopic>? ScriptedPrepTopics { get; set; }
    public string? CapturedPrepTopicsJobDescription { get; private set; }
    public IReadOnlyList<PracticeQuestion>? ScriptedPracticeQuestions { get; set; }
    public PracticeQuestionsArgs? CapturedPracticeQuestionsArgs { get; private set; }

    public void EnqueueQuestion(params string[] tokens) => _questionScripts.Enqueue(tokens);

    public async IAsyncEnumerable<string> NextQuestionAsync(
        InterviewSession session, string candidateAnswer, [EnumeratorCancellation] CancellationToken ct)
    {
        CapturedAnswers.Add(candidateAnswer);

        if (_questionScripts.Count == 0)
        {
            throw new InvalidOperationException("No scripted question; call EnqueueQuestion first.");
        }

        foreach (var token in _questionScripts.Dequeue())
        {
            ct.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return token;
        }
    }

    public Task<Debrief> ScoreAsync(InterviewSession session, CancellationToken ct) =>
        Task.FromResult(ScriptedDebrief
            ?? throw new InvalidOperationException("ScriptedDebrief not set; set it before calling ScoreAsync."));

    public Task<IReadOnlyList<PrepTopic>> SuggestPrepTopicsAsync(string jobDescription, CancellationToken ct)
    {
        CapturedPrepTopicsJobDescription = jobDescription;
        return Task.FromResult(ScriptedPrepTopics
            ?? throw new InvalidOperationException("ScriptedPrepTopics not set; set it before calling SuggestPrepTopicsAsync."));
    }

    public Task<IReadOnlyList<PracticeQuestion>> SuggestPracticeQuestionsAsync(
        string jobDescription,
        string? roleTitle,
        string? seniorityLevel,
        string? topic,
        IReadOnlyList<string> alreadyAskedQuestions,
        CancellationToken ct)
    {
        CapturedPracticeQuestionsArgs = new PracticeQuestionsArgs(
            jobDescription, roleTitle, seniorityLevel, topic, alreadyAskedQuestions);
        return Task.FromResult(ScriptedPracticeQuestions
            ?? throw new InvalidOperationException(
                "ScriptedPracticeQuestions not set; set it before calling SuggestPracticeQuestionsAsync."));
    }
}

public sealed record PracticeQuestionsArgs(
    string JobDescription,
    string? RoleTitle,
    string? SeniorityLevel,
    string? Topic,
    IReadOnlyList<string> AlreadyAskedQuestions);
