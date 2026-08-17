namespace VoiceInterviewer.Domain.Preparation;

public sealed record PracticeQuestion
{
    public string Question { get; }
    public string SuggestedAnswer { get; }

    public PracticeQuestion(string question, string suggestedAnswer)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            throw new ArgumentException("Question must not be empty.", nameof(question));
        }

        if (string.IsNullOrWhiteSpace(suggestedAnswer))
        {
            throw new ArgumentException("SuggestedAnswer must not be empty.", nameof(suggestedAnswer));
        }

        Question = question;
        SuggestedAnswer = suggestedAnswer;
    }
}
