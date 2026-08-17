using Shouldly;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Domain.Tests.Sessions;

public class QuestionPlanTests
{
    [Fact]
    public void Constructor_DefaultTargetQuestionCount_Is16()
    {
        var plan = new QuestionPlan();

        plan.TargetQuestionCount.ShouldBe(16);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(51)]
    public void Constructor_WithTargetOutOfRange_ThrowsArgumentOutOfRangeException(int targetQuestionCount)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new QuestionPlan(targetQuestionCount));
    }

    [Fact]
    public void RecordQuestionAsked_IncrementsAskedCount()
    {
        var plan = new QuestionPlan(3);

        plan.RecordQuestionAsked();

        plan.AskedCount.ShouldBe(1);
    }

    [Fact]
    public void IsComplete_WhenAskedCountReachesTarget_ReturnsTrue()
    {
        var plan = new QuestionPlan(2);

        plan.RecordQuestionAsked();
        plan.RecordQuestionAsked();

        plan.IsComplete.ShouldBeTrue();
    }

    [Fact]
    public void IsComplete_WhenAskedCountBelowTarget_ReturnsFalse()
    {
        var plan = new QuestionPlan(2);

        plan.RecordQuestionAsked();

        plan.IsComplete.ShouldBeFalse();
    }

    [Fact]
    public void Remaining_ReflectsTargetMinusAskedCount()
    {
        var plan = new QuestionPlan(3);

        plan.RecordQuestionAsked();

        plan.Remaining.ShouldBe(2);
    }

    [Fact]
    public void RecordQuestionAsked_WhenAlreadyComplete_ThrowsInvalidOperationException()
    {
        var plan = new QuestionPlan(1);
        plan.RecordQuestionAsked();

        Should.Throw<InvalidOperationException>(() => plan.RecordQuestionAsked());
    }
}
