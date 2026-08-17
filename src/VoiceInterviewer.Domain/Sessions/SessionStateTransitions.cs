namespace VoiceInterviewer.Domain.Sessions;

internal static class SessionStateTransitions
{
    private static readonly Dictionary<SessionState, SessionState[]> Allowed = new()
    {
        [SessionState.NotStarted] = [SessionState.InProgress, SessionState.Abandoned],
        [SessionState.InProgress] = [SessionState.Completing, SessionState.Abandoned],
        [SessionState.Completing] = [SessionState.Scored],
        [SessionState.Scored] = [],
        [SessionState.Abandoned] = []
    };

    public static void Guard(SessionState from, SessionState to)
    {
        if (!Allowed[from].Contains(to))
        {
            throw new InvalidSessionStateTransitionException(from, to);
        }
    }
}
