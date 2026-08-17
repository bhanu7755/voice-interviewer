namespace VoiceInterviewer.Domain.Scoring;

public sealed record SkillScore
{
    public string SkillName { get; }
    public int Score { get; }
    public string Rationale { get; }

    public SkillScore(string skillName, int score, string rationale)
    {
        if (score is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(score));
        }

        SkillName = skillName;
        Score = score;
        Rationale = rationale;
    }
}
