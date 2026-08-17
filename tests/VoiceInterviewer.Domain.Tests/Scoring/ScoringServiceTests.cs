using Shouldly;
using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Domain.Tests.Scoring;

public class ScoringServiceTests
{
    private readonly ScoringService _scoringService = new();

    private static InterviewSession CreateSessionWithTurns(int turnCount, int targetQuestionCount)
    {
        var session = InterviewSession.Create(
            Guid.NewGuid(),
            "Senior .NET Engineer",
            null,
            new QuestionPlan(targetQuestionCount),
            DateTimeOffset.UtcNow);

        session.Begin("Question 1");

        for (var i = 1; i <= turnCount; i++)
        {
            session.SubmitTurn($"Answer {i}", DateTimeOffset.UtcNow);
            if (i < turnCount)
            {
                session.AdvanceToNextQuestion($"Question {i + 1}");
            }
        }

        return session;
    }

    [Fact]
    public void BuildDebrief_ComputesOverallScoreAsRoundedAverageOfSkillScores()
    {
        var session = CreateSessionWithTurns(2, 2);
        SkillScore[] scores = [new("Communication", 70, "r"), new("Problem Solving", 80, "r")];

        var debrief = _scoringService.BuildDebrief(session, scores, "Summary.", [], DateTimeOffset.UtcNow);

        debrief.OverallScore.ShouldBe(75);
    }

    [Fact]
    public void BuildDebrief_WithAverageAtOrAbove85_RecommendsStrongHire()
    {
        var session = CreateSessionWithTurns(2, 2);
        SkillScore[] scores = [new("Communication", 90, "r"), new("Problem Solving", 80, "r")];

        var debrief = _scoringService.BuildDebrief(session, scores, "Summary.", [], DateTimeOffset.UtcNow);

        debrief.Recommendation.ShouldBe(HireRecommendation.StrongHire);
    }

    [Fact]
    public void BuildDebrief_WithAverageBetween70And84_RecommendsHire()
    {
        var session = CreateSessionWithTurns(2, 2);
        SkillScore[] scores = [new("Communication", 70, "r"), new("Problem Solving", 80, "r")];

        var debrief = _scoringService.BuildDebrief(session, scores, "Summary.", [], DateTimeOffset.UtcNow);

        debrief.Recommendation.ShouldBe(HireRecommendation.Hire);
    }

    [Fact]
    public void BuildDebrief_WithAverageBetween50And69_RecommendsNoHire()
    {
        var session = CreateSessionWithTurns(2, 2);
        SkillScore[] scores = [new("Communication", 50, "r"), new("Problem Solving", 60, "r")];

        var debrief = _scoringService.BuildDebrief(session, scores, "Summary.", [], DateTimeOffset.UtcNow);

        debrief.Recommendation.ShouldBe(HireRecommendation.NoHire);
    }

    [Fact]
    public void BuildDebrief_WithAverageBelow50_RecommendsStrongNoHire()
    {
        var session = CreateSessionWithTurns(2, 2);
        SkillScore[] scores = [new("Communication", 30, "r"), new("Problem Solving", 40, "r")];

        var debrief = _scoringService.BuildDebrief(session, scores, "Summary.", [], DateTimeOffset.UtcNow);

        debrief.Recommendation.ShouldBe(HireRecommendation.StrongNoHire);
    }

    [Fact]
    public void BuildDebrief_WithEmptySkillScoreList_ThrowsArgumentException()
    {
        var session = CreateSessionWithTurns(1, 1);

        Should.Throw<ArgumentException>(
            () => _scoringService.BuildDebrief(session, [], "Summary.", [], DateTimeOffset.UtcNow));
    }

    [Fact]
    public void BuildDebrief_SetsQuestionsAskedFromSessionTurnCount_AndQuestionsPlannedFromPlanTarget()
    {
        var session = CreateSessionWithTurns(3, 5);
        SkillScore[] scores = [new("Communication", 80, "r")];

        var debrief = _scoringService.BuildDebrief(session, scores, "Summary.", [], DateTimeOffset.UtcNow);

        debrief.QuestionsAsked.ShouldBe(3);
        debrief.QuestionsPlanned.ShouldBe(5);
    }

    [Fact]
    public void BuildDebrief_PassesThroughAnswerCoachingUnchanged()
    {
        var session = CreateSessionWithTurns(1, 1);
        SkillScore[] scores = [new("Communication", 80, "r")];
        AnswerCoaching[] coaching = [new(1, "A more senior-sounding rewrite.")];

        var debrief = _scoringService.BuildDebrief(session, scores, "Summary.", coaching, DateTimeOffset.UtcNow);

        debrief.AnswerCoaching.ShouldBe(coaching);
    }

    [Theory]
    [InlineData(84, HireRecommendation.Hire)]
    [InlineData(85, HireRecommendation.StrongHire)]
    [InlineData(69, HireRecommendation.NoHire)]
    [InlineData(70, HireRecommendation.Hire)]
    [InlineData(49, HireRecommendation.StrongNoHire)]
    [InlineData(50, HireRecommendation.NoHire)]
    public void ToRecommendation_AtThresholdBoundaries_IsInclusive(int overallScore, HireRecommendation expected)
    {
        ScoringService.ToRecommendation(overallScore).ShouldBe(expected);
    }
}
