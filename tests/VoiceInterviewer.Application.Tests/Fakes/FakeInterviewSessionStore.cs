using System.Collections.Concurrent;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Tests.Fakes;

public sealed class FakeInterviewSessionStore : IInterviewSessionStore
{
    private readonly ConcurrentDictionary<Guid, InterviewSession> _sessions = new();

    public int SaveCount { get; private set; }

    public void Seed(InterviewSession session) => _sessions[session.Id] = session;

    public Task<InterviewSession?> FindAsync(Guid sessionId, CancellationToken ct) =>
        Task.FromResult(_sessions.TryGetValue(sessionId, out var session) ? session : null);

    public Task SaveAsync(InterviewSession session, CancellationToken ct)
    {
        _sessions[session.Id] = session;
        SaveCount++;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<InterviewSession>> ListAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<InterviewSession>>(_sessions.Values.ToList());
}
