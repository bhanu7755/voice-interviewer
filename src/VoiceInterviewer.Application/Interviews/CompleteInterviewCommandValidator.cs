using FluentValidation;

namespace VoiceInterviewer.Application.Interviews;

public sealed class CompleteInterviewCommandValidator : AbstractValidator<CompleteInterviewCommand>
{
    public CompleteInterviewCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEqual(Guid.Empty);
    }
}
