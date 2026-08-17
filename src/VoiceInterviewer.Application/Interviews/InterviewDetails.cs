using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Interviews;

public sealed record InterviewDetails(
    Guid Id,
    string JobDescription,
    string? CandidateName,
    string? RoleTitle,
    string? SeniorityLevel,
    SessionState State,
    IReadOnlyList<Turn> Turns,
    Debrief? Debrief);