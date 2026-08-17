using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Abstractions;

public interface IInterviewSessionStore
{
    Task<InterviewSession?> FindAsync(Guid sessionId, CancellationToken ct);

    Task SaveAsync(InterviewSession session, CancellationToken ct);

    Task<IReadOnlyList<InterviewSession>> ListAsync(CancellationToken ct);
}
