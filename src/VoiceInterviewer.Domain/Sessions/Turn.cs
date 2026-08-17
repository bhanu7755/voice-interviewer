namespace VoiceInterviewer.Domain.Sessions;

public sealed record Turn
{
    public int Index { get; }
    public string Question { get; }
    public string Answer { get; }
    public DateTimeOffset AnsweredAt { get; }

    public Turn(int index, string question, string answer, DateTimeOffset answeredAt)
    {
        if (index < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        if (string.IsNullOrWhiteSpace(question))
        {
            throw new ArgumentException("Question must not be empty.", nameof(question));
        }

        if (string.IsNullOrWhiteSpace(answer))
        {
            throw new ArgumentException("Answer must not be empty.", nameof(answer));
        }

        Index = index;
        Question = question;
        Answer = answer;
        AnsweredAt = answeredAt;
    }
}
