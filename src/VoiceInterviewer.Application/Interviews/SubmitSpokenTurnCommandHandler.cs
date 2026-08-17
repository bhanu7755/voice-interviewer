using System.Runtime.CompilerServices;
using FluentValidation;
using MediatR;
using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Application.Interviews;

public sealed class SubmitSpokenTurnCommandHandler(
    IInterviewSessionStore store,
    ISpeechToText stt,
    IInterviewerBrain brain,
    ITextToSpeech tts,
    IValidator<SubmitSpokenTurnCommand> validator) : IStreamRequestHandler<SubmitSpokenTurnCommand, InterviewStreamChunk>
{
    // Azure's own segmentation timeout (AzureSpeechToText's 800ms) fires a "final" Recognized event
    // at the end of every VAD-detected pause — a normal mid-answer breath or thinking pause, not
    // just the true end of the candidate's answer. Ending the turn on the very first final event
    // cut candidates off mid-sentence (observed live). Instead we keep listening across multiple
    // final segments and only end the turn once no further speech at all has been detected for this
    // longer window.
    private const int EndOfTurnSilenceMs = 2000;

    public async IAsyncEnumerable<InterviewStreamChunk> Handle(
        SubmitSpokenTurnCommand request, [EnumeratorCancellation] CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var session = await store.FindAsync(request.SessionId, ct)
            ?? throw new InterviewSessionNotFoundException(request.SessionId);

        var finalSegments = new List<string>();
        using var silenceCts = new CancellationTokenSource();
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, silenceCts.Token);

        var enumerator = stt.TranscribeAsync(request.AudioIn, linkedCts.Token).GetAsyncEnumerator(linkedCts.Token);
        try
        {
            // Deliberately NOT armed before the loop starts: the client's mic setup (getUserMedia
            // permission prompt, AudioWorklet module load) happens concurrently with this handler
            // starting and can easily exceed this window on its own, before a single audio frame
            // has reached Azure — arming it up front was timing out turns with zero words ever
            // heard (observed live). There is no time limit on waiting for the candidate to start
            // speaking; only once they have started do we watch for them going quiet.
            while (true)
            {
                bool hasNext;
                try
                {
                    hasNext = await enumerator.MoveNextAsync();
                }
                catch (OperationCanceledException) when (silenceCts.IsCancellationRequested && !ct.IsCancellationRequested)
                {
                    break; // end-of-turn silence elapsed with no further speech; finalize what we have
                }

                if (!hasNext)
                {
                    break;
                }

                var transcriptEvent = enumerator.Current;
                yield return new InterviewStreamChunk(null, null, transcriptEvent);

                if (transcriptEvent.IsFinal)
                {
                    finalSegments.Add(transcriptEvent.Text);
                }

                silenceCts.CancelAfter(EndOfTurnSilenceMs); // reset: the candidate is still speaking
            }
        }
        finally
        {
            await enumerator.DisposeAsync();
        }

        var finalAnswer = finalSegments.Count > 0 ? string.Join(" ", finalSegments) : null;
        if (string.IsNullOrWhiteSpace(finalAnswer))
        {
            yield break; // nothing recognized this turn; the client can let the candidate record again
        }

        session.SubmitTurn(finalAnswer, DateTimeOffset.UtcNow);

        await foreach (var chunk in QuestionStreamPipeline.AdvanceAfterAnswer(
            session, finalAnswer, brain, tts, store, ct))
        {
            yield return chunk;
        }
    }
}
