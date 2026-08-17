using FluentValidation;

namespace VoiceInterviewer.Application.Interviews;

public sealed class GetInterviewDetailsQueryValidator : AbstractValidator<GetInterviewDetailsQuery>
{
    public GetInterviewDetailsQueryValidator()
    {
        RuleFor(x => x.SessionId).NotEqual(Guid.Empty);
    }
}