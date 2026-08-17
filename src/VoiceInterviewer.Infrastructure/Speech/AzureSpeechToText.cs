using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Infrastructure.Speech;

public sealed class AzureSpeechToText(string speechKey, string speechRegion) : ISpeechToText
{
    // The blueprint's own ~800ms end-of-turn figure, applied as Azure's own segmentation
    // silence timeout rather than reimplemented as separate silence-tracking logic.
    private const int SegmentationSilenceTimeoutMs = 800;

    public async IAsyncEnumerable<TranscriptEvent> TranscribeAsync(
        ChannelReader<AudioFrame> audioIn, [EnumeratorCancellation] CancellationToken ct)
    {
        var speechConfig = SpeechConfig.FromSubscription(speechKey, speechRegion);
        speechConfig.SpeechRecognitionLanguage = "en-US";
        speechConfig.SetProperty(
            PropertyId.Speech_SegmentationSilenceTimeoutMs, SegmentationSilenceTimeoutMs.ToString());

        var format = AudioStreamFormat.GetWaveFormatPCM(16000, 16, 1);
        using var pushStream = AudioInputStream.CreatePushStream(format);
        using var audioConfig = AudioConfig.FromStreamInput(pushStream);
        using var recognizer = new SpeechRecognizer(speechConfig, audioConfig);

        var events = Channel.CreateUnbounded<TranscriptEvent>();

        recognizer.Recognizing += (_, e) =>
            events.Writer.TryWrite(new TranscriptEvent(e.Result.Text, IsFinal: false, SilenceMs: 0));

        recognizer.Recognized += (_, e) =>
        {
            if (e.Result.Reason == ResultReason.RecognizedSpeech && !string.IsNullOrWhiteSpace(e.Result.Text))
            {
                events.Writer.TryWrite(
                    new TranscriptEvent(e.Result.Text, IsFinal: true, SilenceMs: SegmentationSilenceTimeoutMs));
            }
        };

        recognizer.Canceled += (_, e) => events.Writer.TryComplete(
            e.Reason == CancellationReason.Error ? new InvalidOperationException(e.ErrorDetails) : null);

        recognizer.SessionStopped += (_, _) => events.Writer.TryComplete();

        await recognizer.StartContinuousRecognitionAsync();

        using var pumpCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var pumpTask = PumpAudioAsync(audioIn, pushStream, pumpCts.Token);

        try
        {
            await foreach (var transcriptEvent in events.Reader.ReadAllAsync(ct))
            {
                yield return transcriptEvent;
            }
        }
        finally
        {
            // Runs on early disposal too (e.g. the caller stops after the first final result) —
            // guarantees recognition and the audio pump actually stop rather than leaking.
            pumpCts.Cancel();
            await recognizer.StopContinuousRecognitionAsync();
            try
            {
                await pumpTask;
            }
            catch (OperationCanceledException)
            {
                // expected when we cancel the pump ourselves above
            }
        }
    }

    private static async Task PumpAudioAsync(
        ChannelReader<AudioFrame> audioIn, PushAudioInputStream pushStream, CancellationToken ct)
    {
        try
        {
            await foreach (var frame in audioIn.ReadAllAsync(ct))
            {
                var bytes = frame.Pcm.ToArray();
                pushStream.Write(bytes, bytes.Length);
            }
        }
        finally
        {
            pushStream.Close();
        }
    }
}
