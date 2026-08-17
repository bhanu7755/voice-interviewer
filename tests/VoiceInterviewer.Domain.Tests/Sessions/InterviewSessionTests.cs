using Shouldly;
using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Domain.Tests.Sessions;

public class InterviewSessionTests
{
    private static InterviewSession CreateSession(int targetQuestionCount = 3) =>
        InterviewSession.Create(
            Guid.NewGuid(),
            "Senior .NET Engineer",
            "Jane Doe",
            new QuestionPlan(targetQuestionCount),
            DateTimeOffset.UtcNow);

    private static Debrief SampleDebrief(InterviewSession session) => new(
        [new SkillScore("Communication", 80, "Clear and structured answers.")],
        80,
        HireRecommendation.Hire,
        "Solid candidate overall.",
        [],
        session.Turns.Count,
        session.Plan.TargetQuestionCount,
        DateTimeOffset.UtcNow);

    private static InterviewSession SessionInState(SessionState target, int targetQuestionCount = 2)
    {
        var session = CreateSession(targetQuestionCount);

        switch (target)
        {
            case SessionState.NotStarted:
                break;
            case SessionState.InProgress:
                session.Begin("Tell me about yourself.");
                break;
            case SessionState.Completing:
                session.Begin("Tell me about yourself.");
                session.RequestCompletion();
                break;
            case SessionState.Scored:
                session.Begin("Tell me about yourself.");
                session.RequestCompletion();
                session.CompleteWithDebrief(SampleDebrief(session), DateTimeOffset.UtcNow);
                break;
            case SessionState.Abandoned:
                session.Abandon();
                break;
        }

        return session;
    }

    [Fact]
    public void Create_ReturnsSessionInNotStartedState_WithEmptyTurns()
    {
        var session = CreateSession();

        session.State.ShouldBe(SessionState.NotStarted);
        session.Turns.ShouldBeEmpty();
    }

    [Fact]
    public void Begin_FromNotStarted_TransitionsToInProgress_SetsCurrentQuestion_AndIncrementsAskedCount()
    {
        var session = CreateSession();

        session.Begin("Tell me about yourself.");

        session.State.ShouldBe(SessionState.InProgress);
        session.CurrentQuestion.ShouldBe("Tell me about yourself.");
        session.Plan.AskedCount.ShouldBe(1);
    }

    [Fact]
    public void Begin_WhenAlreadyInProgress_ThrowsInvalidSessionStateTransitionException()
    {
        var session = SessionInState(SessionState.InProgress);

        Should.Throw<InvalidSessionStateTransitionException>(() => session.Begin("Another question."));
    }

    [Theory]
    [InlineData(SessionState.Scored)]
    [InlineData(SessionState.Abandoned)]
    public void Begin_WhenScoredOrAbandoned_ThrowsInvalidSessionStateTransitionException(SessionState terminalState)
    {
        var session = SessionInState(terminalState);

        Should.Throw<InvalidSessionStateTransitionException>(() => session.Begin("Another question."));
    }

    [Fact]
    public void SubmitTurn_WhenInProgress_AppendsTurnPairingCurrentQuestionWithGivenAnswer()
    {
        var session = SessionInState(SessionState.InProgress);
        var answeredAt = DateTimeOffset.UtcNow;

        session.SubmitTurn("I'm a backend engineer.", answeredAt);

        session.Turns.Count.ShouldBe(1);
        session.Turns[0].Question.ShouldBe(session.CurrentQuestion);
        session.Turns[0].Answer.ShouldBe("I'm a backend engineer.");
        session.Turns[0].AnsweredAt.ShouldBe(answeredAt);
    }

    [Fact]
    public void SubmitTurn_DoesNotChangeStateOrAskedCount()
    {
        var session = SessionInState(SessionState.InProgress);
        var askedCountBefore = session.Plan.AskedCount;

        session.SubmitTurn("I'm a backend engineer.", DateTimeOffset.UtcNow);

        session.State.ShouldBe(SessionState.InProgress);
        session.Plan.AskedCount.ShouldBe(askedCountBefore);
    }

    [Fact]
    public void SubmitTurn_WhenNotStarted_ThrowsInvalidSessionStateTransitionException()
    {
        var session = SessionInState(SessionState.NotStarted);

        Should.Throw<InvalidSessionStateTransitionException>(
            () => session.SubmitTurn("An answer.", DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData(SessionState.Completing)]
    [InlineData(SessionState.Scored)]
    [InlineData(SessionState.Abandoned)]
    public void SubmitTurn_WhenCompletingOrScoredOrAbandoned_ThrowsInvalidSessionStateTransitionException(
        SessionState state)
    {
        var session = SessionInState(state);

        Should.Throw<InvalidSessionStateTransitionException>(
            () => session.SubmitTurn("An answer.", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void AdvanceToNextQuestion_WhenInProgressAndPlanNotComplete_SetsCurrentQuestion_AndIncrementsAskedCount()
    {
        var session = SessionInState(SessionState.InProgress, targetQuestionCount: 3);
        session.SubmitTurn("First answer.", DateTimeOffset.UtcNow);

        session.AdvanceToNextQuestion("Second question.");

        session.CurrentQuestion.ShouldBe("Second question.");
        session.Plan.AskedCount.ShouldBe(2);
    }

    [Fact]
    public void AdvanceToNextQuestion_WhenPlanAlreadyComplete_ThrowsInvalidOperationException()
    {
        var session = SessionInState(SessionState.InProgress, targetQuestionCount: 1);
        session.SubmitTurn("First answer.", DateTimeOffset.UtcNow);

        Should.Throw<InvalidOperationException>(() => session.AdvanceToNextQuestion("Second question."));
    }

    [Theory]
    [InlineData(SessionState.NotStarted)]
    [InlineData(SessionState.Completing)]
    [InlineData(SessionState.Scored)]
    [InlineData(SessionState.Abandoned)]
    public void AdvanceToNextQuestion_WhenNotInProgress_ThrowsInvalidSessionStateTransitionException(
        SessionState state)
    {
        var session = SessionInState(state);

        Should.Throw<InvalidSessionStateTransitionException>(() => session.AdvanceToNextQuestion("Next question."));
    }

    [Fact]
    public void RequestCompletion_FromInProgress_TransitionsToCompleting_AndClearsCurrentQuestion()
    {
        var session = SessionInState(SessionState.InProgress);

        session.RequestCompletion();

        session.State.ShouldBe(SessionState.Completing);
        session.CurrentQuestion.ShouldBeNull();
    }

    [Fact]
    public void RequestCompletion_WhenNotStarted_ThrowsInvalidSessionStateTransitionException()
    {
        var session = SessionInState(SessionState.NotStarted);

        Should.Throw<InvalidSessionStateTransitionException>(() => session.RequestCompletion());
    }

    [Theory]
    [InlineData(SessionState.Completing)]
    [InlineData(SessionState.Scored)]
    [InlineData(SessionState.Abandoned)]
    public void RequestCompletion_WhenAlreadyCompletingOrScoredOrAbandoned_ThrowsInvalidSessionStateTransitionException(
        SessionState state)
    {
        var session = SessionInState(state);

        Should.Throw<InvalidSessionStateTransitionException>(() => session.RequestCompletion());
    }

    [Fact]
    public void CompleteWithDebrief_FromCompleting_TransitionsToScored_SetsDebriefAndCompletedAt()
    {
        var session = SessionInState(SessionState.Completing);
        var debrief = SampleDebrief(session);
        var completedAt = DateTimeOffset.UtcNow;

        session.CompleteWithDebrief(debrief, completedAt);

        session.State.ShouldBe(SessionState.Scored);
        session.Debrief.ShouldBe(debrief);
        session.CompletedAt.ShouldBe(completedAt);
    }

    [Theory]
    [InlineData(SessionState.NotStarted)]
    [InlineData(SessionState.InProgress)]
    [InlineData(SessionState.Scored)]
    [InlineData(SessionState.Abandoned)]
    public void CompleteWithDebrief_WhenNotCompleting_ThrowsInvalidSessionStateTransitionException(SessionState state)
    {
        var session = SessionInState(state);

        Should.Throw<InvalidSessionStateTransitionException>(
            () => session.CompleteWithDebrief(SampleDebrief(session), DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData(SessionState.NotStarted)]
    [InlineData(SessionState.InProgress)]
    public void Abandon_FromNotStartedOrInProgress_TransitionsToAbandoned(SessionState state)
    {
        var session = SessionInState(state);

        session.Abandon();

        session.State.ShouldBe(SessionState.Abandoned);
    }

    [Theory]
    [InlineData(SessionState.Scored)]
    [InlineData(SessionState.Abandoned)]
    public void Abandon_WhenAlreadyScoredOrAbandoned_ThrowsInvalidSessionStateTransitionException(SessionState state)
    {
        var session = SessionInState(state);

        Should.Throw<InvalidSessionStateTransitionException>(() => session.Abandon());
    }
}
