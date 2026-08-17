using MediatR;
using VoiceInterviewer.Domain.Preparation;

namespace VoiceInterviewer.Application.Interviews;

public sealed record GetPrepTopicsQuery(string JobDescription) : IRequest<IReadOnlyList<PrepTopic>>;
