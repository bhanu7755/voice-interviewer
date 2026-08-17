using Shouldly;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Application.Tests.Fakes;
using VoiceInterviewer.Application.Tests.TestSupport;
using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Tests.Interviews;

public class CompleteInterviewCommandHandlerTests
{
    private readonly FakeInterviewSessionStore _store = new();
    private readonly FakeInterviewerBrain _brain = new();
    private readonly CompleteInterviewCommandHandler _handler;

    public CompleteInterviewCommandHandlerTests()
    {
        _handler = new CompleteInterviewCommandHandler(
            _store, _brain, new ScoringService(), new CompleteInterviewCommandValidator());
    }

    [Fact]
    public async Task Handle_WhenSessionNotFound_ThrowsInterviewSessionNotFoundException()
    {
        var command = new CompleteInterviewCommand(Guid.NewGuid(), DateTimeOffset.UtcNow);

        await Should.ThrowAsync<InterviewSessionNotFoundException>(
            () => _handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_TransitionsSessionToScored_AndSetsCompletedAt()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 1);
        _store.Seed(session);
        _brain.ScriptedDebrief = InterviewSessionTestFactory.SampleDebrief(session);
        var completedAt = DateTimeOffset.UtcNow;

        await _handler.Handle(new CompleteInterviewCommand(session.Id, completedAt), CancellationToken.None);

        session.State.ShouldBe(SessionState.Scored);
        session.CompletedAt.ShouldBe(completedAt);
    }

    [Fact]
    public async Task Handle_RecomputesOverallScoreAndRecommendation_IgnoringBrainSuppliedValues()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress);
        _store.Seed(session);
        SkillScore[] skillScores = [new("Communication", 90, "r"), new("Problem Solving", 80, "r")];
        _brain.ScriptedDebrief = new Debrief(
            skillScores, 1, HireRecommendation.StrongNoHire, "Raw summary.", [], 999, 999, DateTimeOffset.UtcNow);

        var debrief = await _handler.Handle(
            new CompleteInterviewCommand(session.Id, DateTimeOffset.UtcNow), CancellationToken.None);

        debrief.OverallScore.ShouldBe(85);
        debrief.Recommendation.ShouldBe(HireRecommendation.StrongHire);
        debrief.OverallSummary.ShouldBe("Raw summary.");
        debrief.QuestionsAsked.ShouldBe(session.Turns.Count);
        debrief.QuestionsPlanned.ShouldBe(session.Plan.TargetQuestionCount);
    }

    [Fact]
    public async Task Handle_PassesThroughAnswerCoaching_FromBrainOutput()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress);
        _store.Seed(session);
        AnswerCoaching[] coaching = [new(1, "A more senior-sounding rewrite.")];
        _brain.ScriptedDebrief = new Debrief(
            [new SkillScore("Communication", 80, "r")], 80, HireRecommendation.Hire,
            "Summary.", coaching, 999, 999, DateTimeOffset.UtcNow);

        var debrief = await _handler.Handle(
            new CompleteInterviewCommand(session.Id, DateTimeOffset.UtcNow), CancellationToken.None);

        debrief.AnswerCoaching.ShouldBe(coaching);
    }

    [Fact]
    public async Task Handle_AllowsEarlyCompletion_BeforePlanIsComplete()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 10);
        _store.Seed(session);
        _brain.ScriptedDebrief = InterviewSessionTestFactory.SampleDebrief(session);

        await _handler.Handle(new CompleteInterviewCommand(session.Id, DateTimeOffset.UtcNow), CancellationToken.None);

        session.State.ShouldBe(SessionState.Scored);
    }

    [Theory]
    [InlineData(SessionState.NotStarted)]
    [InlineData(SessionState.Completing)]
    [InlineData(SessionState.Scored)]
    [InlineData(SessionState.Abandoned)]
    public async Task Handle_WhenSessionNotInProgress_ThrowsInvalidSessionStateTransitionException(SessionState state)
    {
        var session = InterviewSessionTestFactory.InState(state);
        _store.Seed(session);

        var command = new CompleteInterviewCommand(session.Id, DateTimeOffset.UtcNow);

        await Should.ThrowAsync<InvalidSessionStateTransitionException>(
            () => _handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WhenScoringFails_SessionRemainsInProgress_AndIsRetryable()
    {
        // Regression test: session.RequestCompletion() must not run before brain.ScoreAsync
        // succeeds. It used to run first, and since IInterviewSessionStore holds this same object
        // reference, a scoring failure (e.g. Claude returning malformed JSON) left the session
        // permanently stuck in Completing — every retry then failed immediately with an
        // invalid-transition error instead of actually retrying scoring (observed live).
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress);
        _store.Seed(session);
        // ScriptedDebrief deliberately left unset so FakeInterviewerBrain.ScoreAsync throws.

        await Should.ThrowAsync<InvalidOperationException>(
            () => _handler.Handle(new CompleteInterviewCommand(session.Id, DateTimeOffset.UtcNow), CancellationToken.None));

        session.State.ShouldBe(SessionState.InProgress);

        _brain.ScriptedDebrief = InterviewSessionTestFactory.SampleDebrief(session);
        var debrief = await _handler.Handle(
            new CompleteInterviewCommand(session.Id, DateTimeOffset.UtcNow), CancellationToken.None);

        session.State.ShouldBe(SessionState.Scored);
        debrief.ShouldBe(session.Debrief);
    }

    [Fact]
    public async Task Handle_SavesCompletedSessionExactlyOnce()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress);
        _store.Seed(session);
        _brain.ScriptedDebrief = InterviewSessionTestFactory.SampleDebrief(session);

        await _handler.Handle(new CompleteInterviewCommand(session.Id, DateTimeOffset.UtcNow), CancellationToken.None);

        _store.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_ReturnsFinalDebrief_MatchingSessionDebrief()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress);
        _store.Seed(session);
        _brain.ScriptedDebrief = InterviewSessionTestFactory.SampleDebrief(session);

        var debrief = await _handler.Handle(
            new CompleteInterviewCommand(session.Id, DateTimeOffset.UtcNow), CancellationToken.None);

        debrief.ShouldBe(session.Debrief);
    }
}
