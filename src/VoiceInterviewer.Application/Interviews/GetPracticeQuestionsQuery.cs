using MediatR;
using VoiceInterviewer.Domain.Preparation;

namespace VoiceInterviewer.Application.Interviews;

public sealed record GetPracticeQuestionsQuery(
    string JobDescription,
    string? RoleTitle,
    string? SeniorityLevel,
    string? Topic,
    IReadOnlyList<string> AlreadyAskedQuestions) : IRequest<IReadOnlyList<PracticeQuestion>>;
