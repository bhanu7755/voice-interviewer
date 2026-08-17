using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Infrastructure.Persistence;

// Flat, trivially-serializable mirror of InterviewSession's public state. InterviewSession itself
// has a private constructor and private-set properties (Phase 1's state machine deliberately
// disallows arbitrary construction), so it can't be serialized/deserialized directly without
// leaking a persistence concern into Domain via [JsonConstructor]/[JsonInclude] attributes.
// SessionSnapshotMapper converts between the two; System.Text.Json only ever sees this record.
public sealed record SessionSnapshot(
    Guid Id,
    string JobDescription,
    string? CandidateName,
    string? RoleTitle,
    string? SeniorityLevel,
    string? InterviewerPersona,
    int TargetQuestionCount,
    int AskedCount,
    SessionState State,
    string? CurrentQuestion,
    DebriefSnapshot? Debrief,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    List<TurnSnapshot> Turns);

public sealed record TurnSnapshot(int Index, string Question, string Answer, DateTimeOffset AnsweredAt);

public sealed record DebriefSnapshot(
    List<SkillScoreSnapshot> SkillScores,
    int OverallScore,
    HireRecommendation Recommendation,
    string OverallSummary,
    List<AnswerCoachingSnapshot> AnswerCoaching,
    int QuestionsAsked,
    int QuestionsPlanned,
    DateTimeOffset ScoredAt);

public sealed record SkillScoreSnapshot(string SkillName, int Score, string Rationale);

public sealed record AnswerCoachingSnapshot(int QuestionIndex, string SuggestedAnswer);
