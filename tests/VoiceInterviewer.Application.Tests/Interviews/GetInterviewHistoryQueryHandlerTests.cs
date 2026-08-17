using Shouldly;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Application.Tests.Fakes;
using VoiceInterviewer.Application.Tests.TestSupport;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Tests.Interviews;

public class GetInterviewHistoryQueryHandlerTests
{
    private readonly FakeInterviewSessionStore _store = new();
    private readonly GetInterviewHistoryQueryHandler _handler;

    public GetInterviewHistoryQueryHandlerTests()
    {
        _handler = new GetInterviewHistoryQueryHandler(_store);
    }

    [Fact]
    public async Task Handle_WhenNoSessionsExist_ReturnsEmptyList()
    {
        var result = await _handler.Handle(new GetInterviewHistoryQuery(), CancellationToken.None);

        result.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_ReturnsOneSummaryPerStoredSession()
    {
        _store.Seed(InterviewSessionTestFactory.InState(SessionState.InProgress));
        _store.Seed(InterviewSessionTestFactory.InState(SessionState.Scored));

        var result = await _handler.Handle(new GetInterviewHistoryQuery(), CancellationToken.None);

        result.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_OrdersResultsByCreatedAtDescending()
    {
        var older = InterviewSession.Create(
            Guid.NewGuid(), "JD", null, new QuestionPlan(3), DateTimeOffset.UtcNow.AddDays(-2));
        var newer = InterviewSession.Create(
            Guid.NewGuid(), "JD", null, new QuestionPlan(3), DateTimeOffset.UtcNow);
        _store.Seed(older);
        _store.Seed(newer);

        var result = await _handler.Handle(new GetInterviewHistoryQuery(), CancellationToken.None);

        result[0].Id.ShouldBe(newer.Id);
        result[1].Id.ShouldBe(older.Id);
    }

    [Fact]
    public async Task Handle_WhenSessionScored_IncludesOverallScoreAndRecommendation()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.Scored);
        _store.Seed(session);

        var result = await _handler.Handle(new GetInterviewHistoryQuery(), CancellationToken.None);

        result[0].OverallScore.ShouldBe(session.Debrief!.OverallScore);
        result[0].Recommendation.ShouldBe(session.Debrief.Recommendation);
    }

    [Fact]
    public async Task Handle_WhenSessionNotScored_OverallScoreAndRecommendationAreNull()
    {
        _store.Seed(InterviewSessionTestFactory.InState(SessionState.InProgress));

        var result = await _handler.Handle(new GetInterviewHistoryQuery(), CancellationToken.None);

        result[0].OverallScore.ShouldBeNull();
        result[0].Recommendation.ShouldBeNull();
    }
}