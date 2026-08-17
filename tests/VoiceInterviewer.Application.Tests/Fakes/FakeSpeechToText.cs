using System.Runtime.CompilerServices;
using System.Threading.Channels;
using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Application.Tests.Fakes;

public sealed class FakeSpeechToText : ISpeechToText
{
    private readonly Queue<TranscriptEvent[]> _scripts = new();

    public void EnqueueTranscriptEvents(params TranscriptEvent[] events) => _scripts.Enqueue(events);

    public async IAsyncEnumerable<TranscriptEvent> TranscribeAsync(
        ChannelReader<AudioFrame> audioIn, [EnumeratorCancellation] CancellationToken ct)
    {
        if (_scripts.Count == 0)
        {
            throw new InvalidOperationException("No scripted transcript events; call EnqueueTranscriptEvents first.");
        }

        foreach (var transcriptEvent in _scripts.Dequeue())
        {
            ct.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return transcriptEvent;
        }
    }
}
