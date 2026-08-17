using FluentValidation;
using MediatR;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Domain.Preparation;

namespace VoiceInterviewer.Application.Interviews;

public sealed class GetPrepTopicsQueryHandler(
    IInterviewerBrain brain,
    IValidator<GetPrepTopicsQuery> validator) : IRequestHandler<GetPrepTopicsQuery, IReadOnlyList<PrepTopic>>
{
    public async Task<IReadOnlyList<PrepTopic>> Handle(GetPrepTopicsQuery request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await brain.SuggestPrepTopicsAsync(request.JobDescription, ct);
    }
}
