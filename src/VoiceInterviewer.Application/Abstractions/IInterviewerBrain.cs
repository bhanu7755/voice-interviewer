using VoiceInterviewer.Domain.Preparation;
using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Abstractions;

/// <summary>Interviewer brain — streams the next question token by token.</summary>
public interface IInterviewerBrain
{
    IAsyncEnumerable<string> NextQuestionAsync(
        InterviewSession session,
        string candidateAnswer,
        CancellationToken ct);

    Task<Debrief> ScoreAsync(InterviewSession session, CancellationToken ct);

    Task<IReadOnlyList<PrepTopic>> SuggestPrepTopicsAsync(string jobDescription, CancellationToken ct);

    Task<IReadOnlyList<PracticeQuestion>> SuggestPracticeQuestionsAsync(
        string jobDescription,
        string? roleTitle,
        string? seniorityLevel,
        string? topic,
        IReadOnlyList<string> alreadyAskedQuestions,
        CancellationToken ct);
}
