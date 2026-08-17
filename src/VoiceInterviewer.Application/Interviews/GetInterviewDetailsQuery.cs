using MediatR;

namespace VoiceInterviewer.Application.Interviews;

public sealed record GetInterviewDetailsQuery(Guid SessionId) : IRequest<InterviewDetails>;