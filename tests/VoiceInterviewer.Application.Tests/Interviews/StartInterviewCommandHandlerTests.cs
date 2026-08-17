using FluentValidation;
using Shouldly;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Application.Tests.Fakes;
using VoiceInterviewer.Application.Tests.TestSupport;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Tests.Interviews;

public class StartInterviewCommandHandlerTests
{
    private readonly FakeInterviewSessionStore _store = new();
    private readonly FakeInterviewerBrain _brain = new();
    private readonly FakeTextToSpeech _tts = new();
    private readonly StartInterviewCommandHandler _handler;

    public StartInterviewCommandHandlerTests()
    {
        _handler = new StartInterviewCommandHandler(_store, _brain, _tts, new StartInterviewCommandValidator());
    }

    private static StartInterviewCommand CreateCommand(Guid? sessionId = null, int? targetQuestionCount = null) =>
        new(sessionId ?? Guid.NewGuid(), "Senior .NET Engineer", "Jane Doe", targetQuestionCount);

    private static List<string> TextTokens(IEnumerable<InterviewStreamChunk> chunks) =>
        chunks.Select(c => c.TextToken).Where(t => t is not null).Select(t => t!).ToList();

    [Fact]
    public async Task Handle_StreamsBrainTokensInOrder()
    {
        _brain.EnqueueQuestion("Tell", " me", " about yourself.");

        var chunks = await _handler.Handle(CreateCommand(), CancellationToken.None).ToListAsync();

        TextTokens(chunks).ShouldBe(["Tell", " me", " about yourself."]);
    }

    [Fact]
    public async Task Handle_WhenSentenceCompletesWithinStream_SynthesizesEachSentenceAndYieldsAudioChunks()
    {
        _brain.EnqueueQuestion("Tell me about yourself.", " Any other notes");

        var chunks = await _handler.Handle(CreateCommand(), CancellationToken.None).ToListAsync();

        chunks.Count(c => c.SentenceAudio is not null).ShouldBe(2);
        _tts.SynthesizedSentences.ShouldBe(["Tell me about yourself.", "Any other notes"]);
    }

    [Fact]
    public async Task Handle_PassesEmptyStringAsCandidateAnswer_ForFirstQuestion()
    {
        _brain.EnqueueQuestion("Q1");

        await _handler.Handle(CreateCommand(), CancellationToken.None).ToListAsync();

        _brain.CapturedAnswers.Count.ShouldBe(1);
        _brain.CapturedAnswers[0].ShouldBe(string.Empty);
    }

    [Fact]
    public async Task Handle_AfterStreamDrained_BeginsSessionWithConcatenatedFirstQuestion()
    {
        _brain.EnqueueQuestion("Tell", " me", " about yourself.");
        var sessionId = Guid.NewGuid();

        await _handler.Handle(CreateCommand(sessionId), CancellationToken.None).ToListAsync();

        var saved = await _store.FindAsync(sessionId, CancellationToken.None);
        saved.ShouldNotBeNull();
        saved.State.ShouldBe(SessionState.InProgress);
        saved.CurrentQuestion.ShouldBe("Tell me about yourself.");
        saved.Plan.AskedCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_SavesSessionExactlyOnceAfterStreamCompletes_NotBeforehand()
    {
        _brain.EnqueueQuestion("Tell", " me");

        await using var enumerator = _handler.Handle(CreateCommand(), CancellationToken.None).GetAsyncEnumerator();
        await enumerator.MoveNextAsync();

        _store.SaveCount.ShouldBe(0);

        while (await enumerator.MoveNextAsync())
        {
        }

        _store.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_UsesDefaultTargetQuestionCount_WhenNotSpecified()
    {
        _brain.EnqueueQuestion("Q1");
        var sessionId = Guid.NewGuid();

        await _handler.Handle(CreateCommand(sessionId, targetQuestionCount: null), CancellationToken.None)
            .ToListAsync();

        var saved = await _store.FindAsync(sessionId, CancellationToken.None);
        saved!.Plan.TargetQuestionCount.ShouldBe(16);
    }

    [Fact]
    public async Task Handle_UsesProvidedTargetQuestionCount_WhenSpecified()
    {
        _brain.EnqueueQuestion("Q1");
        var sessionId = Guid.NewGuid();

        await _handler.Handle(CreateCommand(sessionId, targetQuestionCount: 5), CancellationToken.None)
            .ToListAsync();

        var saved = await _store.FindAsync(sessionId, CancellationToken.None);
        saved!.Plan.TargetQuestionCount.ShouldBe(5);
    }

    [Fact]
    public async Task Handle_WhenRolePersonaFieldsSupplied_SavesSessionWithThemSet()
    {
        _brain.EnqueueQuestion("Q1");
        var sessionId = Guid.NewGuid();
        var command = new StartInterviewCommand(
            sessionId, "Senior .NET Engineer", "Jane Doe", null,
            "Backend Engineer", "Senior", "Friendly Coach");

        await _handler.Handle(command, CancellationToken.None).ToListAsync();

        var saved = await _store.FindAsync(sessionId, CancellationToken.None);
        saved!.RoleTitle.ShouldBe("Backend Engineer");
        saved.SeniorityLevel.ShouldBe("Senior");
        saved.InterviewerPersona.ShouldBe("Friendly Coach");
    }

    [Fact]
    public async Task Handle_SynthesizesOpeningQuestionWithVoiceMatchingInterviewerPersona()
    {
        _brain.EnqueueQuestion("Tell me about yourself.");
        var command = new StartInterviewCommand(
            Guid.NewGuid(), "Senior .NET Engineer", "Jane Doe", null,
            InterviewerPersona: "Formal Panel");

        await _handler.Handle(command, CancellationToken.None).ToListAsync();

        var expectedVoice = new VoiceProfile("en-GB-RyanNeural");
        _tts.CapturedVoices.ShouldAllBe(v => v == expectedVoice);
    }

    [Fact]
    public async Task Handle_WhenJobDescriptionEmpty_ThrowsValidationException()
    {
        var command = new StartInterviewCommand(Guid.NewGuid(), "", null, null);

        await Should.ThrowAsync<ValidationException>(
            () => _handler.Handle(command, CancellationToken.None).ToListAsync());
    }
}
