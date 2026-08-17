namespace VoiceInterviewer.Domain.Sessions;

public sealed class QuestionPlan
{
    public const int DefaultQuestionCount = 16;
    private const int MinQuestionCount = 1;
    private const int MaxQuestionCount = 50;

    public int TargetQuestionCount { get; }
    public int AskedCount { get; private set; }
    public bool IsComplete => AskedCount >= TargetQuestionCount;
    public int Remaining => Math.Max(0, TargetQuestionCount - AskedCount);

    public QuestionPlan(int targetQuestionCount = DefaultQuestionCount)
    {
        if (targetQuestionCount is < MinQuestionCount or > MaxQuestionCount)
        {
            throw new ArgumentOutOfRangeException(nameof(targetQuestionCount));
        }

        TargetQuestionCount = targetQuestionCount;
    }

    public void RecordQuestionAsked()
    {
        if (IsComplete)
        {
            throw new InvalidOperationException("Question plan already complete.");
        }

        AskedCount++;
    }
}
