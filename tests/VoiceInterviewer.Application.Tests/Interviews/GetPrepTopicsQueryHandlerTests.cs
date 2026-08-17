using FluentValidation;
using Shouldly;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Application.Tests.Fakes;
using VoiceInterviewer.Domain.Preparation;

namespace VoiceInterviewer.Application.Tests.Interviews;

public class GetPrepTopicsQueryHandlerTests
{
    private readonly FakeInterviewerBrain _brain = new();
    private readonly GetPrepTopicsQueryHandler _handler;

    public GetPrepTopicsQueryHandlerTests()
    {
        _handler = new GetPrepTopicsQueryHandler(_brain, new GetPrepTopicsQueryValidator());
    }

    [Fact]
    public async Task Handle_ReturnsTopicsFromBrain_ForTheGivenJobDescription()
    {
        _brain.ScriptedPrepTopics = [new PrepTopic("C# async/await", "Review Task-based patterns.")];

        var result = await _handler.Handle(new GetPrepTopicsQuery("Senior .NET Engineer"), CancellationToken.None);

        result.ShouldBe(_brain.ScriptedPrepTopics);
        _brain.CapturedPrepTopicsJobDescription.ShouldBe("Senior .NET Engineer");
    }

    [Fact]
    public async Task Handle_WhenJobDescriptionIsEmpty_ThrowsValidationException()
    {
        await Should.ThrowAsync<ValidationException>(
            () => _handler.Handle(new GetPrepTopicsQuery(""), CancellationToken.None));
    }
}
