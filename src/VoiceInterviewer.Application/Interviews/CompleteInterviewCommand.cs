using MediatR;
using VoiceInterviewer.Domain.Scoring;

namespace VoiceInterviewer.Application.Interviews;

public sealed record CompleteInterviewCommand(
    Guid SessionId,
    DateTimeOffset CompletedAt) : IRequest<Debrief>;
