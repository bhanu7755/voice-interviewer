using Shouldly;
using VoiceInterviewer.Domain.Scoring;

namespace VoiceInterviewer.Domain.Tests.Scoring;

public class SkillScoreTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Constructor_WithScoreOutOfRange_ThrowsArgumentOutOfRangeException(int score)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new SkillScore("Communication", score, "Rationale."));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void Constructor_WithBoundaryValidScores_SetsProperties(int score)
    {
        var skillScore = new SkillScore("Communication", score, "Rationale.");

        skillScore.Score.ShouldBe(score);
        skillScore.SkillName.ShouldBe("Communication");
        skillScore.Rationale.ShouldBe("Rationale.");
    }
}
