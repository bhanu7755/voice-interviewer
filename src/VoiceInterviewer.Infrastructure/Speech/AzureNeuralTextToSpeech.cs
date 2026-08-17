using System.Runtime.CompilerServices;
using Microsoft.CognitiveServices.Speech;
using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Infrastructure.Speech;

public sealed class AzureNeuralTextToSpeech(string speechKey, string speechRegion) : ITextToSpeech
{
    public async IAsyncEnumerable<byte[]> SynthesizeAsync(
        string sentence, VoiceProfile voice, [EnumeratorCancellation] CancellationToken ct)
    {
        var speechConfig = SpeechConfig.FromSubscription(speechKey, speechRegion);
        speechConfig.SpeechSynthesisVoiceName = voice.VoiceName;
        // Headerless raw PCM, not a RIFF/WAV container: for a streaming result, the SDK would have
        // to write the RIFF header before the total length is known, so its data-length field can't
        // be correct — strict demuxers (e.g. Edge's FFmpeg-based one) reject that. The caller
        // (QuestionStreamPipeline, which already buffers a full sentence before use) wraps this raw
        // PCM in a correctly-sized WAV header once the true length is known. 24kHz/16-bit/mono here
        // must match the header-writing constants there.
        speechConfig.SetSpeechSynthesisOutputFormat(SpeechSynthesisOutputFormat.Raw24Khz16BitMonoPcm);

        using var synthesizer = new SpeechSynthesizer(speechConfig, null);
        using var result = await synthesizer.StartSpeakingTextAsync(sentence);
        using var audioDataStream = AudioDataStream.FromResult(result);

        var buffer = new byte[4096];
        while (true)
        {
            ct.ThrowIfCancellationRequested();

            // ReadData is a blocking pull call; offload it so the async iterator's thread isn't blocked.
            var filled = await Task.Run(() => audioDataStream.ReadData(buffer), ct);
            if (filled == 0)
            {
                yield break;
            }

            yield return buffer[..(int)filled];
        }
    }
}
