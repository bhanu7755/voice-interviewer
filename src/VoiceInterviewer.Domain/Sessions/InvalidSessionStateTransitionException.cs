namespace VoiceInterviewer.Domain.Sessions;

public sealed class InvalidSessionStateTransitionException : Exception
{
    public SessionState From { get; }
    public SessionState To { get; }

    public InvalidSessionStateTransitionException(SessionState from, SessionState to)
        : base($"Cannot transition from {from} to {to}.")
    {
        From = from;
        To = to;
    }
}
