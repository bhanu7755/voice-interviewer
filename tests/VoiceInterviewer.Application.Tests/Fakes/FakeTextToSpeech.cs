using System.Runtime.CompilerServices;
using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Application.Tests.Fakes;

public sealed class FakeTextToSpeech : ITextToSpeech
{
    private static readonly byte[] FakeAudioChunk = [1, 2, 3];

    public List<string> SynthesizedSentences { get; } = [];
    public List<VoiceProfile> CapturedVoices { get; } = [];

    public async IAsyncEnumerable<byte[]> SynthesizeAsync(
        string sentence, VoiceProfile voice, [EnumeratorCancellation] CancellationToken ct)
    {
        SynthesizedSentences.Add(sentence);
        CapturedVoices.Add(voice);
        await Task.Yield();
        yield return FakeAudioChunk;
    }
}
