using MediatR;
using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Application.Interviews;

public sealed class GetInterviewHistoryQueryHandler(IInterviewSessionStore store)
    : IRequestHandler<GetInterviewHistoryQuery, IReadOnlyList<InterviewSummary>>
{
    public async Task<IReadOnlyList<InterviewSummary>> Handle(GetInterviewHistoryQuery request, CancellationToken ct)
    {
        var sessions = await store.ListAsync(ct);

        return sessions
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new InterviewSummary(
                s.Id,
                s.JobDescription,
                s.CandidateName,
                s.RoleTitle,
                s.SeniorityLevel,
                s.State,
                s.CreatedAt,
                s.CompletedAt,
                s.Debrief?.OverallScore,
                s.Debrief?.Recommendation))
            .ToList();
    }
}