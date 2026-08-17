using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Infrastructure.Persistence;

// Public (not internal) specifically so SessionSnapshotMapperTests can exercise it directly without
// InternalsVisibleTo plumbing — this mapper's replay logic is the riskiest hand-written part of
// persistence and deserves direct, Azure-free unit test coverage.
public static class SessionSnapshotMapper
{
    public static SessionSnapshot ToSnapshot(InterviewSession session) => new(
        session.Id,
        session.JobDescription,
        session.CandidateName,
        session.RoleTitle,
        session.SeniorityLevel,
        session.InterviewerPersona,
        session.Plan.TargetQuestionCount,
        session.Plan.AskedCount,
        session.State,
        session.CurrentQuestion,
        session.Debrief is null ? null : ToSnapshot(session.Debrief),
        session.CreatedAt,
        session.CompletedAt,
        session.Turns.Select(t => new TurnSnapshot(t.Index, t.Question, t.Answer, t.AnsweredAt)).ToList());

    private static DebriefSnapshot ToSnapshot(Debrief debrief) => new(
        debrief.SkillScores.Select(s => new SkillScoreSnapshot(s.SkillName, s.Score, s.Rationale)).ToList(),
        debrief.OverallScore,
        debrief.Recommendation,
        debrief.OverallSummary,
        debrief.AnswerCoaching.Select(c => new AnswerCoachingSnapshot(c.QuestionIndex, c.SuggestedAnswer)).ToList(),
        debrief.QuestionsAsked,
        debrief.QuestionsPlanned,
        debrief.ScoredAt);

    // Reconstructs a session by replaying the exact same guarded domain methods that originally
    // produced its state, rather than bypassing InterviewSession's private constructor/setters.
    // Every field this needs is already publicly gettable, and QuestionPlan's existing public
    // RecordQuestionAsked() (invoked indirectly via Begin/AdvanceToNextQuestion) is enough to
    // rebuild AskedCount — so this requires zero changes to VoiceInterviewer.Domain.
    public static InterviewSession FromSnapshot(SessionSnapshot snapshot)
    {
        var plan = new QuestionPlan(snapshot.TargetQuestionCount);
        var session = InterviewSession.Create(
            snapshot.Id, snapshot.JobDescription, snapshot.CandidateName, plan, snapshot.CreatedAt,
            snapshot.RoleTitle, snapshot.SeniorityLevel, snapshot.InterviewerPersona);

        if (snapshot.State == SessionState.NotStarted)
        {
            return session;
        }

        if (snapshot.State == SessionState.Abandoned && snapshot.Turns.Count == 0)
        {
            session.Abandon();
            return session;
        }

        session.Begin(snapshot.Turns.Count > 0 ? snapshot.Turns[0].Question : snapshot.CurrentQuestion!);

        for (var i = 0; i < snapshot.Turns.Count; i++)
        {
            var turn = snapshot.Turns[i];
            session.SubmitTurn(turn.Answer, turn.AnsweredAt);

            if (i + 1 < snapshot.Turns.Count)
            {
                session.AdvanceToNextQuestion(snapshot.Turns[i + 1].Question);
            }
        }

        // AskedCount == Turns.Count + 1 means one more question was asked than answered — an
        // in-progress, not-yet-answered pending question that needs restoring. Only applies when
        // there's at least one turn already: with zero turns, Begin(...) above already accounts
        // for that same first pending question (AskedCount goes to 1 on its own), so applying this
        // again would double-count it.
        if (snapshot.Turns.Count > 0 && snapshot.AskedCount == snapshot.Turns.Count + 1)
        {
            session.AdvanceToNextQuestion(snapshot.CurrentQuestion!);
        }

        switch (snapshot.State)
        {
            case SessionState.InProgress:
                break;
            case SessionState.Scored:
                session.RequestCompletion();
                session.CompleteWithDebrief(FromSnapshot(snapshot.Debrief!), snapshot.CompletedAt!.Value);
                break;
            case SessionState.Abandoned:
                session.Abandon();
                break;
            default:
                throw new InvalidOperationException(
                    $"Unexpected persisted session state '{snapshot.State}': Completing is a transient "
                    + "in-process state that should never reach the store (CompleteInterviewCommandHandler "
                    + "only saves once, after both RequestCompletion and CompleteWithDebrief succeed).");
        }

        return session;
    }

    private static Debrief FromSnapshot(DebriefSnapshot snapshot) => new(
        snapshot.SkillScores.Select(s => new SkillScore(s.SkillName, s.Score, s.Rationale)).ToList(),
        snapshot.OverallScore,
        snapshot.Recommendation,
        snapshot.OverallSummary,
        snapshot.AnswerCoaching.Select(c => new AnswerCoaching(c.QuestionIndex, c.SuggestedAnswer)).ToList(),
        snapshot.QuestionsAsked,
        snapshot.QuestionsPlanned,
        snapshot.ScoredAt);
}
