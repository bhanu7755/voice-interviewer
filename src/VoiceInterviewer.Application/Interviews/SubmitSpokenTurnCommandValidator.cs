using FluentValidation;

namespace VoiceInterviewer.Application.Interviews;

public sealed class SubmitSpokenTurnCommandValidator : AbstractValidator<SubmitSpokenTurnCommand>
{
    public SubmitSpokenTurnCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEqual(Guid.Empty);
    }
}
