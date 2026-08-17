using FluentValidation;
using Shouldly;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Application.Tests.Fakes;
using VoiceInterviewer.Domain.Preparation;

namespace VoiceInterviewer.Application.Tests.Interviews;

public class GetPracticeQuestionsQueryHandlerTests
{
    private readonly FakeInterviewerBrain _brain = new();
    private readonly GetPracticeQuestionsQueryHandler _handler;

    public GetPracticeQuestionsQueryHandlerTests()
    {
        _handler = new GetPracticeQuestionsQueryHandler(_brain, new GetPracticeQuestionsQueryValidator());
    }

    [Fact]
    public async Task Handle_ReturnsQuestionsFromBrain_ForwardingAllArgs()
    {
        _brain.ScriptedPracticeQuestions = [new PracticeQuestion("Explain async/await.", "It lets you...")];
        var alreadyAsked = new[] { "Tell me about yourself." };

        var result = await _handler.Handle(
            new GetPracticeQuestionsQuery(
                "Senior .NET Engineer", "Backend Engineer", "Senior", "C# async/await", alreadyAsked),
            CancellationToken.None);

        result.ShouldBe(_brain.ScriptedPracticeQuestions);
        _brain.CapturedPracticeQuestionsArgs.ShouldNotBeNull();
        _brain.CapturedPracticeQuestionsArgs!.JobDescription.ShouldBe("Senior .NET Engineer");
        _brain.CapturedPracticeQuestionsArgs.RoleTitle.ShouldBe("Backend Engineer");
        _brain.CapturedPracticeQuestionsArgs.SeniorityLevel.ShouldBe("Senior");
        _brain.CapturedPracticeQuestionsArgs.Topic.ShouldBe("C# async/await");
        _brain.CapturedPracticeQuestionsArgs.AlreadyAskedQuestions.ShouldBe(alreadyAsked);
    }

    [Fact]
    public async Task Handle_WhenTopicIsNull_StillSucceeds()
    {
        _brain.ScriptedPracticeQuestions = [new PracticeQuestion("Q1", "A1")];

        var result = await _handler.Handle(
            new GetPracticeQuestionsQuery("Senior .NET Engineer", null, null, null, []),
            CancellationToken.None);

        result.ShouldBe(_brain.ScriptedPracticeQuestions);
        _brain.CapturedPracticeQuestionsArgs!.Topic.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WhenJobDescriptionIsEmpty_ThrowsValidationException()
    {
        await Should.ThrowAsync<ValidationException>(
            () => _handler.Handle(
                new GetPracticeQuestionsQuery("", null, null, null, []), CancellationToken.None));
    }
}
