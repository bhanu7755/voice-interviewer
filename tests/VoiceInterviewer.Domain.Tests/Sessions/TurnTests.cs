using Shouldly;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Domain.Tests.Sessions;

public class TurnTests
{
    [Fact]
    public void Constructor_SetsAllProperties()
    {
        var answeredAt = DateTimeOffset.UtcNow;

        var turn = new Turn(1, "What is your greatest strength?", "Problem solving.", answeredAt);

        turn.Index.ShouldBe(1);
        turn.Question.ShouldBe("What is your greatest strength?");
        turn.Answer.ShouldBe("Problem solving.");
        turn.AnsweredAt.ShouldBe(answeredAt);
    }

    [Theory]
    [InlineData("", "An answer.")]
    [InlineData("   ", "An answer.")]
    [InlineData("A question.", "")]
    [InlineData("A question.", "   ")]
    public void Constructor_WithEmptyQuestionOrAnswer_ThrowsArgumentException(string question, string answer)
    {
        Should.Throw<ArgumentException>(() => new Turn(1, question, answer, DateTimeOffset.UtcNow));
    }
}
