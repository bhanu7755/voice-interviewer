using FluentValidation;
using MediatR;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Domain.Preparation;

namespace VoiceInterviewer.Application.Interviews;

public sealed class GetPracticeQuestionsQueryHandler(
    IInterviewerBrain brain,
    IValidator<GetPracticeQuestionsQuery> validator)
    : IRequestHandler<GetPracticeQuestionsQuery, IReadOnlyList<PracticeQuestion>>
{
    public async Task<IReadOnlyList<PracticeQuestion>> Handle(GetPracticeQuestionsQuery request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await brain.SuggestPracticeQuestionsAsync(
            request.JobDescription, request.RoleTitle, request.SeniorityLevel, request.Topic,
            request.AlreadyAskedQuestions, ct);
    }
}
