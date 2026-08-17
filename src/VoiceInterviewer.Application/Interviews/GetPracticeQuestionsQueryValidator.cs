using FluentValidation;

namespace VoiceInterviewer.Application.Interviews;

public sealed class GetPracticeQuestionsQueryValidator : AbstractValidator<GetPracticeQuestionsQuery>
{
    public GetPracticeQuestionsQueryValidator()
    {
        RuleFor(x => x.JobDescription).NotEmpty().MaximumLength(10_000);

        When(x => x.Topic is not null, () => RuleFor(x => x.Topic!).MaximumLength(200));
    }
}
