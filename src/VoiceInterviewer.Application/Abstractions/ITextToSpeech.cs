namespace VoiceInterviewer.Application.Abstractions;

/// <summary>Streaming TTS — takes a sentence, yields audio chunks.</summary>
public interface ITextToSpeech
{
    IAsyncEnumerable<byte[]> SynthesizeAsync(
        string sentence,
        VoiceProfile voice,
        CancellationToken ct);
}
