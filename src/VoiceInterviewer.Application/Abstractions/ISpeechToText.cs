using System.Threading.Channels;

namespace VoiceInterviewer.Application.Abstractions;

/// <summary>Streaming STT — emits interim + final transcripts as the candidate speaks.</summary>
public interface ISpeechToText
{
    IAsyncEnumerable<TranscriptEvent> TranscribeAsync(
        ChannelReader<AudioFrame> audioIn,
        CancellationToken ct);
}
