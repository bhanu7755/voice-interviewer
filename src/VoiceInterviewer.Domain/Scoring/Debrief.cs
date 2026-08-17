namespace VoiceInterviewer.Domain.Scoring;

public sealed record Debrief(
    IReadOnlyList<SkillScore> SkillScores,
    int OverallScore,
    HireRecommendation Recommendation,
    string OverallSummary,
    IReadOnlyList<AnswerCoaching> AnswerCoaching,
    int QuestionsAsked,
    int QuestionsPlanned,
    DateTimeOffset ScoredAt);
