namespace VoiceInterviewer.Application.Interviews;

public sealed class InterviewSessionNotFoundException(Guid sessionId)
    : Exception($"Interview session '{sessionId}' was not found.")
{
    public Guid SessionId { get; } = sessionId;
}
