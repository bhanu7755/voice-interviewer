namespace VoiceInterviewer.Domain.Sessions;

public enum SessionState
{
    NotStarted,
    InProgress,
    Completing,
    Scored,
    Abandoned
}
