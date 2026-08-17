using FluentValidation;

namespace VoiceInterviewer.Application.Interviews;

public sealed class SubmitTurnCommandValidator : AbstractValidator<SubmitTurnCommand>
{
    public SubmitTurnCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEqual(Guid.Empty);
        RuleFor(x => x.Answer).NotEmpty();
    }
}
