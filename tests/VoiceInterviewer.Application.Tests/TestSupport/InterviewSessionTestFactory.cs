using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Tests.TestSupport;

internal static class InterviewSessionTestFactory
{
    public static InterviewSession Create(int targetQuestionCount = 3, Guid? id = null) =>
        InterviewSession.Create(
            id ?? Guid.NewGuid(),
            "Senior .NET Engineer",
            "Jane Doe",
            new QuestionPlan(targetQuestionCount),
            DateTimeOffset.UtcNow);

    public static InterviewSession InState(SessionState target, int targetQuestionCount = 2, Guid? id = null)
    {
        var session = Create(targetQuestionCount, id);

        switch (target)
        {
            case SessionState.NotStarted:
                break;
            case SessionState.InProgress:
                session.Begin("Tell me about yourself.");
                break;
            case SessionState.Completing:
                session.Begin("Tell me about yourself.");
                session.RequestCompletion();
                break;
            case SessionState.Scored:
                session.Begin("Tell me about yourself.");
                session.RequestCompletion();
                session.CompleteWithDebrief(SampleDebrief(session), DateTimeOffset.UtcNow);
                break;
            case SessionState.Abandoned:
                session.Abandon();
                break;
        }

        return session;
    }

    public static Debrief SampleDebrief(InterviewSession session) => new(
        [new SkillScore("Communication", 80, "Clear and structured answers.")],
        80,
        HireRecommendation.Hire,
        "Solid candidate overall.",
        [],
        session.Turns.Count,
        session.Plan.TargetQuestionCount,
        DateTimeOffset.UtcNow);
}
