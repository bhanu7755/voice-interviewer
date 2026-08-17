using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Interviews;

public sealed record InterviewSummary(
    Guid Id,
    string JobDescription,
    string? CandidateName,
    string? RoleTitle,
    string? SeniorityLevel,
    SessionState State,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    int? OverallScore,
    HireRecommendation? Recommendation);