using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Domain.Scoring;

public sealed class ScoringService
{
    public const int StrongHireThreshold = 85;
    public const int HireThreshold = 70;
    public const int NoHireThreshold = 50;

    public Debrief BuildDebrief(
        InterviewSession session,
        IReadOnlyList<SkillScore> skillScores,
        string overallSummary,
        IReadOnlyList<AnswerCoaching> answerCoaching,
        DateTimeOffset scoredAt)
    {
        if (skillScores.Count == 0)
        {
            throw new ArgumentException("At least one skill score is required.", nameof(skillScores));
        }

        var overallScore = (int)Math.Round(skillScores.Average(s => s.Score));

        return new Debrief(
            skillScores,
            overallScore,
            ToRecommendation(overallScore),
            overallSummary,
            answerCoaching,
            session.Turns.Count,
            session.Plan.TargetQuestionCount,
            scoredAt);
    }

    public static HireRecommendation ToRecommendation(int overallScore) => overallScore switch
    {
        >= StrongHireThreshold => HireRecommendation.StrongHire,
        >= HireThreshold => HireRecommendation.Hire,
        >= NoHireThreshold => HireRecommendation.NoHire,
        _ => HireRecommendation.StrongNoHire
    };
}
