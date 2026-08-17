using System.Threading.Channels;
using Shouldly;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Application.Tests.Fakes;
using VoiceInterviewer.Application.Tests.TestSupport;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Tests.Interviews;

public class SubmitSpokenTurnCommandHandlerTests
{
    private readonly FakeInterviewSessionStore _store = new();
    private readonly FakeSpeechToText _stt = new();
    private readonly FakeInterviewerBrain _brain = new();
    private readonly FakeTextToSpeech _tts = new();
    private readonly SubmitSpokenTurnCommandHandler _handler;

    public SubmitSpokenTurnCommandHandlerTests()
    {
        _handler = new SubmitSpokenTurnCommandHandler(
            _store, _stt, _brain, _tts, new SubmitSpokenTurnCommandValidator());
    }

    private static ChannelReader<AudioFrame> EmptyAudioIn() => Channel.CreateUnbounded<AudioFrame>().Reader;

    private static SubmitSpokenTurnCommand CreateCommand(Guid sessionId) => new(sessionId, EmptyAudioIn());

    [Fact]
    public async Task Handle_WhenSessionNotFound_ThrowsInterviewSessionNotFoundException()
    {
        _stt.EnqueueTranscriptEvents(new TranscriptEvent("An answer.", true, 800));

        await Should.ThrowAsync<InterviewSessionNotFoundException>(
            () => _handler.Handle(CreateCommand(Guid.NewGuid()), CancellationToken.None).ToListAsync());
    }

    [Fact]
    public async Task Handle_StreamsInterimAndFinalTranscriptEvents_InOrder()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 3);
        _store.Seed(session);
        _stt.EnqueueTranscriptEvents(
            new TranscriptEvent("I'm", false, 0),
            new TranscriptEvent("I'm a backend", false, 0),
            new TranscriptEvent("I'm a backend engineer.", true, 800));
        _brain.EnqueueQuestion("Next", " question.");

        var chunks = await _handler.Handle(CreateCommand(session.Id), CancellationToken.None).ToListAsync();

        var transcripts = chunks.Select(c => c.Transcript).Where(t => t is not null).Select(t => t!.Text).ToList();
        transcripts.ShouldBe(["I'm", "I'm a backend", "I'm a backend engineer."]);
    }

    [Fact]
    public async Task Handle_OnFirstFinalTranscript_SubmitsTurnAndAdvancesToNextQuestion()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 3);
        _store.Seed(session);
        var currentQuestion = session.CurrentQuestion;
        _stt.EnqueueTranscriptEvents(new TranscriptEvent("I'm a backend engineer.", true, 800));
        _brain.EnqueueQuestion("Next", " question.");

        await _handler.Handle(CreateCommand(session.Id), CancellationToken.None).ToListAsync();

        session.Turns.Count.ShouldBe(1);
        session.Turns[0].Question.ShouldBe(currentQuestion);
        session.Turns[0].Answer.ShouldBe("I'm a backend engineer.");
        session.CurrentQuestion.ShouldBe("Next question.");
        session.Plan.AskedCount.ShouldBe(2);
        _store.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_WithMultipleFinalSegments_AccumulatesThemIntoOneAnswer()
    {
        // Regression test: a mid-answer pause fires a "final" Recognized event too, but the turn
        // must not end there — only once the underlying transcript stream itself completes (here,
        // once FakeSpeechToText's scripted events run out) should the segments be joined.
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 3);
        _store.Seed(session);
        _stt.EnqueueTranscriptEvents(
            new TranscriptEvent("I recently worked on a project", true, 800),
            new TranscriptEvent("using C sharp and Azure Functions.", true, 800));
        _brain.EnqueueQuestion("Next", " question.");

        await _handler.Handle(CreateCommand(session.Id), CancellationToken.None).ToListAsync();

        session.Turns.Count.ShouldBe(1);
        session.Turns[0].Answer.ShouldBe("I recently worked on a project using C sharp and Azure Functions.");
    }

    [Fact]
    public async Task Handle_WhenNoFinalTranscriptEver_DoesNotSubmitTurn()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 3);
        _store.Seed(session);
        _stt.EnqueueTranscriptEvents(new TranscriptEvent("still talking", false, 0));

        await _handler.Handle(CreateCommand(session.Id), CancellationToken.None).ToListAsync();

        session.Turns.ShouldBeEmpty();
        _store.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_WhenFinalTranscriptIsBlank_DoesNotSubmitTurn()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 3);
        _store.Seed(session);
        _stt.EnqueueTranscriptEvents(new TranscriptEvent("   ", true, 800));

        await _handler.Handle(CreateCommand(session.Id), CancellationToken.None).ToListAsync();

        session.Turns.ShouldBeEmpty();
        _store.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_WhenPlanBecomesComplete_YieldsNoFurtherChunksAfterFinalTranscript()
    {
        var session = InterviewSessionTestFactory.InState(SessionState.InProgress, targetQuestionCount: 1);
        _store.Seed(session);
        _stt.EnqueueTranscriptEvents(new TranscriptEvent("Final answer.", true, 800));

        var chunks = await _handler.Handle(CreateCommand(session.Id), CancellationToken.None).ToListAsync();

        chunks.Count(c => c.TextToken is not null).ShouldBe(0);
        chunks.Count(c => c.SentenceAudio is not null).ShouldBe(0);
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
        _stt.EnqueueTranscriptEvents(new TranscriptEvent("An answer.", true, 800));

        await Should.ThrowAsync<InvalidSessionStateTransitionException>(
            () => _handler.Handle(CreateCommand(session.Id), CancellationToken.None).ToListAsync());
    }
}