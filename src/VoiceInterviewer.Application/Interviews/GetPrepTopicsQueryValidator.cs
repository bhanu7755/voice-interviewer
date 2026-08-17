using FluentValidation;

namespace VoiceInterviewer.Application.Interviews;

public sealed class GetPrepTopicsQueryValidator : AbstractValidator<GetPrepTopicsQuery>
{
    public GetPrepTopicsQueryValidator()
    {
        RuleFor(x => x.JobDescription).NotEmpty().MaximumLength(10_000);
    }
}
