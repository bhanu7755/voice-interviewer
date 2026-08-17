using Shouldly;
using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;
using VoiceInterviewer.Infrastructure.Persistence;

namespace VoiceInterviewer.Infrastructure.Tests.Persistence;

public class SessionSnapshotMapperTests
{
    private static InterviewSession CreateSession(int targetQuestionCount = 3, Guid? id = null) =>
        InterviewSession.Create(
            id ?? Guid.NewGuid(),
            "Senior .NET Engineer",
            "Jane Doe",
            new QuestionPlan(targetQuestionCount),
            DateTimeOffset.UtcNow,
            "Backend Engineer",
            "Senior",
            "Friendly Coach");

    private static void AssertRoundTripsCorrectly(InterviewSession original)
    {
        var snapshot = SessionSnapshotMapper.ToSnapshot(original);
        var restored = SessionSnapshotMapper.FromSnapshot(snapshot);

        restored.Id.ShouldBe(original.Id);
        restored.JobDescription.ShouldBe(original.JobDescription);
        restored.CandidateName.ShouldBe(original.CandidateName);
        restored.RoleTitle.ShouldBe(original.RoleTitle);
        restored.SeniorityLevel.ShouldBe(original.SeniorityLevel);
        restored.InterviewerPersona.ShouldBe(original.InterviewerPersona);
        restored.Plan.TargetQuestionCount.ShouldBe(original.Plan.TargetQuestionCount);
        restored.Plan.AskedCount.ShouldBe(original.Plan.AskedCount);
        restored.State.ShouldBe(original.State);
        restored.CurrentQuestion.ShouldBe(original.CurrentQuestion);
        restored.CreatedAt.ShouldBe(original.CreatedAt);
        restored.CompletedAt.ShouldBe(original.CompletedAt);

        restored.Turns.Count.ShouldBe(original.Turns.Count);
        for (var i = 0; i < original.Turns.Count; i++)
        {
            restored.Turns[i].Index.ShouldBe(original.Turns[i].Index);
            restored.Turns[i].Question.ShouldBe(original.Turns[i].Question);
            restored.Turns[i].Answer.ShouldBe(original.Turns[i].Answer);
            restored.Turns[i].AnsweredAt.ShouldBe(original.Turns[i].AnsweredAt);
        }

        if (original.Debrief is null)
        {
            restored.Debrief.ShouldBeNull();
        }
        else
        {
            restored.Debrief.ShouldNotBeNull();
            restored.Debrief!.OverallScore.ShouldBe(original.Debrief.OverallScore);
            restored.Debrief.Recommendation.ShouldBe(original.Debrief.Recommendation);
            restored.Debrief.OverallSummary.ShouldBe(original.Debrief.OverallSummary);
            restored.Debrief.QuestionsAsked.ShouldBe(original.Debrief.QuestionsAsked);
            restored.Debrief.QuestionsPlanned.ShouldBe(original.Debrief.QuestionsPlanned);
            restored.Debrief.ScoredAt.ShouldBe(original.Debrief.ScoredAt);
            restored.Debrief.SkillScores.Count.ShouldBe(original.Debrief.SkillScores.Count);
            restored.Debrief.AnswerCoaching.Count.ShouldBe(original.Debrief.AnswerCoaching.Count);
        }
    }

    [Fact]
    public void RoundTrip_NotStarted()
    {
        var session = CreateSession();

        AssertRoundTripsCorrectly(session);
    }

    [Fact]
    public void RoundTrip_InProgress_WithZeroTurns_PendingFirstQuestion()
    {
        var session = CreateSession();
        session.Begin("Tell me about yourself.");

        AssertRoundTripsCorrectly(session);
    }

    [Fact]
    public void RoundTrip_InProgress_WithTurnsAndAPendingQuestion()
    {
        var session = CreateSession(targetQuestionCount: 5);
        session.Begin("Tell me about yourself.");
        session.SubmitTurn("I'm a backend engineer.", DateTimeOffset.UtcNow);
        session.AdvanceToNextQuestion("What's your favorite project?");
        session.SubmitTurn("A voice interview platform.", DateTimeOffset.UtcNow);
        session.AdvanceToNextQuestion("Tell me about a challenge you faced.");

        AssertRoundTripsCorrectly(session);
    }

    [Fact]
    public void RoundTrip_InProgress_WithTurnsButNoPendingQuestion()
    {
        // The "readyToFinish" shape: plan is complete, last question already answered, no further
        // question was ever generated because SubmitTurnCommandHandler's own logic never calls the
        // brain again once Plan.IsComplete is true.
        var session = CreateSession(targetQuestionCount: 1);
        session.Begin("Tell me about yourself.");
        session.SubmitTurn("I'm a backend engineer.", DateTimeOffset.UtcNow);

        AssertRoundTripsCorrectly(session);
    }

    [Fact]
    public void RoundTrip_Scored_WithFullDebrief()
    {
        var session = CreateSession(targetQuestionCount: 1);
        session.Begin("Tell me about yourself.");
        session.SubmitTurn("I'm a backend engineer.", DateTimeOffset.UtcNow);
        session.RequestCompletion();
        var debrief = new Debrief(
            [new SkillScore("Communication", 80, "Clear and structured answers.")],
            80,
            HireRecommendation.Hire,
            "Solid candidate overall.",
            [new AnswerCoaching(1, "A more senior-sounding rewrite.")],
            session.Turns.Count,
            session.Plan.TargetQuestionCount,
            DateTimeOffset.UtcNow);
        session.CompleteWithDebrief(debrief, DateTimeOffset.UtcNow);

        AssertRoundTripsCorrectly(session);
    }

    [Fact]
    public void RoundTrip_Abandoned_FromNotStarted()
    {
        var session = CreateSession();
        session.Abandon();

        AssertRoundTripsCorrectly(session);
    }

    [Fact]
    public void RoundTrip_Abandoned_FromInProgress_WithTurnsAlreadyAsked()
    {
        var session = CreateSession(targetQuestionCount: 5);
        session.Begin("Tell me about yourself.");
        session.SubmitTurn("I'm a backend engineer.", DateTimeOffset.UtcNow);
        session.AdvanceToNextQuestion("What's your favorite project?");
        session.Abandon();

        AssertRoundTripsCorrectly(session);
    }
}