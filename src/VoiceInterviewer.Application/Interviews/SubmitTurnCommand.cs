using MediatR;

namespace VoiceInterviewer.Application.Interviews;

public sealed record SubmitTurnCommand(
    Guid SessionId,
    string Answer,
    DateTimeOffset AnsweredAt) : IStreamRequest<InterviewStreamChunk>;
