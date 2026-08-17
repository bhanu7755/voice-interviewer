using FluentValidation;
using Shouldly;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Application.Tests.Fakes;
using VoiceInterviewer.Application.Tests.TestSupport;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Tests.Interviews;

public class SubmitTurnCommandHandlerTests
{
    private readonly FakeInterviewSessionStore _store = new();
    private readonly FakeInterviewerBrain _brain = new();
    private readonly FakeTextToSpeech _tts = new();
    private readonly SubmitTurnCommandHandler _handler;

    public SubmitTurnCommandHandlerTests()
    {
        _handler = new SubmitTurnCommandHandler(_store, _brain, _tts, new SubmitTurnCommandValidator());
    }

    private static List<string> TextTokens(IEnumerable<InterviewStreamChunk> chunks) =>
        chunks.Select(c => c.TextToken).Where(t => t is not null).Select(t => t!).ToList();

    [Fact]
    public async Task Handle_WhenSessionNotFound_ThrowsInterviewSessionNotFoundException()
    {
        var command = new SubmitTurnCommand(Guid.NewGuid(), "An answer.", DateTimeOffset.UtcNow);

        await Should.ThrowAsync<InterviewSessionNotFoundException>(
            () => _handler.Handle(command, CancellationToken.None).ToListAsync());
    }

    [Fact]
    public async Task Handle_PairsAnswerWithCurrentQuestion_AsNewTurn()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 3);
        _store.Seed(session);
        var currentQuestion = session.CurrentQuestion;
        var answeredAt = DateTimeOffset.UtcNow;
        _brain.EnqueueQuestion("Next", " question.");

        var command = new SubmitTurnCommand(session.Id, "I'm a backend engineer.", answeredAt);
        await _handler.Handle(command, CancellationToken.None).ToListAsync();

        session.Turns.Count.ShouldBe(1);
        session.Turns[0].Question.ShouldBe(currentQuestion);
        session.Turns[0].Answer.ShouldBe("I'm a backend engineer.");
        session.Turns[0].AnsweredAt.ShouldBe(answeredAt);
    }

    [Fact]
    public async Task Handle_WhenPlanNotComplete_StreamsNextQuestionTokens_AndAdvancesCurrentQuestion()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 3);
        _store.Seed(session);
        _brain.EnqueueQuestion("Next", " question.");

        var command = new SubmitTurnCommand(session.Id, "An answer.", DateTimeOffset.UtcNow);
        var chunks = await _handler.Handle(command, CancellationToken.None).ToListAsync();

        TextTokens(chunks).ShouldBe(["Next", " question."]);
        session.CurrentQuestion.ShouldBe("Next question.");
        session.Plan.AskedCount.ShouldBe(2);
        _store.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_WhenSentenceCompletesWithinStream_SynthesizesAndYieldsAudioChunk()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 3);
        _store.Seed(session);
        _brain.EnqueueQuestion("Next question.", " Anything else");

        var command = new SubmitTurnCommand(session.Id, "An answer.", DateTimeOffset.UtcNow);
        var chunks = await _handler.Handle(command, CancellationToken.None).ToListAsync();

        chunks.Count(c => c.SentenceAudio is not null).ShouldBe(2);
        _tts.SynthesizedSentences.ShouldBe(["Next question.", "Anything else"]);
    }

    [Theory]
    [InlineData("Formal Panel", "en-GB-RyanNeural")]
    [InlineData("Rapid-fire Technical", "en-US-GuyNeural")]
    [InlineData("Friendly Coach", "en-AU-WilliamNeural")]
    [InlineData(null, "en-AU-WilliamNeural")]
    public async Task Handle_SynthesizesWithVoiceMatchingInterviewerPersona(string? persona, string expectedVoiceName)
    {
        var session = InterviewSession.Create(
            Guid.NewGuid(), "Senior .NET Engineer", "Jane Doe", new QuestionPlan(3), DateTimeOffset.UtcNow,
            interviewerPersona: persona);
        session.Begin("Tell me about yourself.");
        _store.Seed(session);
        _brain.EnqueueQuestion("Next question.");

        var command = new SubmitTurnCommand(session.Id, "An answer.", DateTimeOffset.UtcNow);
        await _handler.Handle(command, CancellationToken.None).ToListAsync();

        var expectedVoice = new VoiceProfile(expectedVoiceName);
        _tts.CapturedVoices.ShouldAllBe(v => v == expectedVoice);
    }

    [Fact]
    public async Task Handle_WhenPlanBecomesComplete_YieldsNoTokensAndDoesNotCallBrain()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 1);
        _store.Seed(session);

        var command = new SubmitTurnCommand(session.Id, "Final answer.", DateTimeOffset.UtcNow);
        var chunks = await _handler.Handle(command, CancellationToken.None).ToListAsync();

        chunks.ShouldBeEmpty();
        _brain.CapturedAnswers.ShouldBeEmpty();
        _store.SaveCount.ShouldBe(1);
    }

    [Theory]
    [InlineData(SessionState.NotStarted)]
    [InlineData(SessionState.Completing)]
    [InlineData(SessionState.Scored)]
    [InlineData(SessionState.Abandoned)]
    public async Task Handle_WhenSessionNotInProgress_ThrowsInvalidSessionStateTransitionException(SessionState state)
    {
        var session = InterviewSessionTestFactory.InState(state);
        _store.Seed(session);

        var command = new SubmitTurnCommand(session.Id, "An answer.", DateTimeOffset.UtcNow);

        await Should.ThrowAsync<InvalidSessionStateTransitionException>(
            () => _handler.Handle(command, CancellationToken.None).ToListAsync());
    }

    [Fact]
    public async Task Handle_WhenAnswerEmpty_ThrowsValidationException()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress);
        _store.Seed(session);

        var command = new SubmitTurnCommand(session.Id, "", DateTimeOffset.UtcNow);

        await Should.ThrowAsync<ValidationException>(
            () => _handler.Handle(command, CancellationToken.None).ToListAsync());
    }
}
