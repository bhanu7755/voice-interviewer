using MediatR;

namespace VoiceInterviewer.Application.Interviews;

public sealed record GetInterviewHistoryQuery : IRequest<IReadOnlyList<InterviewSummary>>;