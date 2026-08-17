using FluentValidation;
using MediatR;
using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Application.Interviews;

public sealed class GetInterviewDetailsQueryHandler(
    IInterviewSessionStore store,
    IValidator<GetInterviewDetailsQuery> validator) : IRequestHandler<GetInterviewDetailsQuery, InterviewDetails>
{
    public async Task<InterviewDetails> Handle(GetInterviewDetailsQuery request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var session = await store.FindAsync(request.SessionId, ct)
            ?? throw new InterviewSessionNotFoundException(request.SessionId);

        return new InterviewDetails(
            session.Id,
            session.JobDescription,
            session.CandidateName,
            session.RoleTitle,
            session.SeniorityLevel,
            session.State,
            session.Turns,
            session.Debrief);
    }
}