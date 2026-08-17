using FluentValidation;
using Shouldly;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Application.Tests.Fakes;
using VoiceInterviewer.Application.Tests.TestSupport;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Tests.Interviews;

public class GetInterviewDetailsQueryHandlerTests
{
    private readonly FakeInterviewSessionStore _store = new();
    private readonly GetInterviewDetailsQueryHandler _handler;

    public GetInterviewDetailsQueryHandlerTests()
    {
        _handler = new GetInterviewDetailsQueryHandler(_store, new GetInterviewDetailsQueryValidator());
    }

    [Fact]
    public async Task Handle_WhenSessionNotFound_ThrowsInterviewSessionNotFoundException()
    {
        var query = new GetInterviewDetailsQuery(Guid.NewGuid());

        await Should.ThrowAsync<InterviewSessionNotFoundException>(
            () => _handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ForScoredSession_ReturnsTurnsAndDebriefMatchingSource()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.Scored, targetQuestionCount: 1);
        _store.Seed(session);

        var result = await _handler.Handle(new GetInterviewDetailsQuery(session.Id), CancellationToken.None);

        result.Turns.ShouldBe(session.Turns);
        result.Debrief.ShouldBe(session.Debrief);
        result.State.ShouldBe(SessionState.Scored);
    }

    [Fact]
    public async Task Handle_ForInProgressSession_ReturnsTurnsWithNullDebrief()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress);
        _store.Seed(session);

        var result = await _handler.Handle(new GetInterviewDetailsQuery(session.Id), CancellationToken.None);

        result.Debrief.ShouldBeNull();
        result.State.ShouldBe(SessionState.InProgress);
    }

    [Fact]
    public async Task Handle_WhenSessionIdEmpty_ThrowsValidationException()
    {
        var query = new GetInterviewDetailsQuery(Guid.Empty);

        await Should.ThrowAsync<ValidationException>(() => _handler.Handle(query, CancellationToken.None));
    }
}