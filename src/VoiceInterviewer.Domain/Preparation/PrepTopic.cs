namespace VoiceInterviewer.Domain.Preparation;

public sealed record PrepTopic
{
    public string Title { get; }
    public string Description { get; }

    public PrepTopic(string title, string description)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title must not be empty.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Description must not be empty.", nameof(description));
        }

        Title = title;
        Description = description;
    }
}
