using Shouldly;
using VoiceInterviewer.Domain.Sessions;
using VoiceInterviewer.Infrastructure.Persistence;

namespace VoiceInterviewer.Infrastructure.Tests.Persistence;

public class InMemorySessionStoreTests
{
    private static InterviewSession CreateSession(Guid? id = null) =>
        InterviewSession.Create(
            id ?? Guid.NewGuid(),
            "Senior .NET Engineer",
            "Jane Doe",
            new QuestionPlan(3),
            DateTimeOffset.UtcNow);

    [Fact]
    public async Task FindAsync_WhenSessionNotSaved_ReturnsNull()
    {
        var store = new InMemorySessionStore();

        var found = await store.FindAsync(Guid.NewGuid(), CancellationToken.None);

        found.ShouldBeNull();
    }

    [Fact]
    public async Task SaveAsync_ThenFindAsync_ReturnsSameSession()
    {
        var store = new InMemorySessionStore();
        var session = CreateSession();

        await store.SaveAsync(session, CancellationToken.None);
        var found = await store.FindAsync(session.Id, CancellationToken.None);

        found.ShouldBeSameAs(session);
    }

    [Fact]
    public async Task SaveAsync_WithSameId_OverwritesPreviousEntry()
    {
        var store = new InMemorySessionStore();
        var id = Guid.NewGuid();
        var first = CreateSession(id);
        var second = CreateSession(id);

        await store.SaveAsync(first, CancellationToken.None);
        await store.SaveAsync(second, CancellationToken.None);
        var found = await store.FindAsync(id, CancellationToken.None);

        found.ShouldBeSameAs(second);
    }

    [Fact]
    public async Task ListAsync_ReturnsAllSavedSessions()
    {
        var store = new InMemorySessionStore();
        var first = CreateSession();
        var second = CreateSession();

        await store.SaveAsync(first, CancellationToken.None);
        await store.SaveAsync(second, CancellationToken.None);
        var all = await store.ListAsync(CancellationToken.None);

        all.Count.ShouldBe(2);
        all.ShouldContain(first);
        all.ShouldContain(second);
    }
}
