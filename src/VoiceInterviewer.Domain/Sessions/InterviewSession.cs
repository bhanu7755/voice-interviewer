using VoiceInterviewer.Domain.Scoring;

namespace VoiceInterviewer.Domain.Sessions;

public sealed class InterviewSession
{
    private readonly List<Turn> _turns = [];

    public Guid Id { get; }
    public string JobDescription { get; }
    public string? CandidateName { get; }
    public string? RoleTitle { get; }
    public string? SeniorityLevel { get; }
    public string? InterviewerPersona { get; }
    public QuestionPlan Plan { get; }
    public SessionState State { get; private set; }
    public string? CurrentQuestion { get; private set; }
    public Debrief? Debrief { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public IReadOnlyList<Turn> Turns => _turns;

    private InterviewSession(
        Guid id,
        string jobDescription,
        string? candidateName,
        QuestionPlan plan,
        DateTimeOffset createdAt,
        string? roleTitle,
        string? seniorityLevel,
        string? interviewerPersona)
    {
        Id = id;
        JobDescription = jobDescription;
        CandidateName = candidateName;
        Plan = plan;
        CreatedAt = createdAt;
        RoleTitle = roleTitle;
        SeniorityLevel = seniorityLevel;
        InterviewerPersona = interviewerPersona;
        State = SessionState.NotStarted;
    }

    public static InterviewSession Create(
        Guid id,
        string jobDescription,
        string? candidateName,
        QuestionPlan plan,
        DateTimeOffset createdAt,
        string? roleTitle = null,
        string? seniorityLevel = null,
        string? interviewerPersona = null)
    {
        if (string.IsNullOrWhiteSpace(jobDescription))
        {
            throw new ArgumentException("Job description must not be empty.", nameof(jobDescription));
        }

        return new InterviewSession(
            id, jobDescription, candidateName, plan, createdAt, roleTitle, seniorityLevel, interviewerPersona);
    }

    public void Begin(string firstQuestion)
    {
        SessionStateTransitions.Guard(State, SessionState.InProgress);
        State = SessionState.InProgress;
        CurrentQuestion = firstQuestion;
        Plan.RecordQuestionAsked();
    }

    public void SubmitTurn(string answer, DateTimeOffset answeredAt)
    {
        EnsureInProgress();
        var turn = new Turn(_turns.Count + 1, CurrentQuestion!, answer, answeredAt);
        _turns.Add(turn);
    }

    public void AdvanceToNextQuestion(string nextQuestion)
    {
        EnsureInProgress();
        if (Plan.IsComplete)
        {
            throw new InvalidOperationException("Question plan already complete.");
        }

        CurrentQuestion = nextQuestion;
        Plan.RecordQuestionAsked();
    }

    public void RequestCompletion()
    {
        SessionStateTransitions.Guard(State, SessionState.Completing);
        State = SessionState.Completing;
        CurrentQuestion = null;
    }

    public void CompleteWithDebrief(Debrief debrief, DateTimeOffset completedAt)
    {
        SessionStateTransitions.Guard(State, SessionState.Scored);
        State = SessionState.Scored;
        Debrief = debrief;
        CompletedAt = completedAt;
    }

    public void Abandon()
    {
        SessionStateTransitions.Guard(State, SessionState.Abandoned);
        State = SessionState.Abandoned;
    }

    private void EnsureInProgress()
    {
        if (State != SessionState.InProgress)
        {
            throw new InvalidSessionStateTransitionException(State, SessionState.InProgress);
        }
    }
}
