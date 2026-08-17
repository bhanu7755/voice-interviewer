using MediatR;

namespace VoiceInterviewer.Application.Interviews;

public sealed record StartInterviewCommand(
    Guid SessionId,
    string JobDescription,
    string? CandidateName,
    int? TargetQuestionCount,
    string? RoleTitle = null,
    string? SeniorityLevel = null,
    string? InterviewerPersona = null) : IStreamRequest<InterviewStreamChunk>;
