using FluentValidation;

namespace VoiceInterviewer.Application.Interviews;

public sealed class StartInterviewCommandValidator : AbstractValidator<StartInterviewCommand>
{
    public StartInterviewCommandValidator()
    {
        RuleFor(x => x.JobDescription).NotEmpty().MaximumLength(10_000);

        When(x => x.TargetQuestionCount.HasValue, () =>
        {
            RuleFor(x => x.TargetQuestionCount!.Value).InclusiveBetween(1, 50);
        });

        When(x => x.RoleTitle is not null, () => RuleFor(x => x.RoleTitle!).MaximumLength(200));
        When(x => x.SeniorityLevel is not null, () => RuleFor(x => x.SeniorityLevel!).MaximumLength(200));
        When(x => x.InterviewerPersona is not null, () => RuleFor(x => x.InterviewerPersona!).MaximumLength(200));
    }
}
