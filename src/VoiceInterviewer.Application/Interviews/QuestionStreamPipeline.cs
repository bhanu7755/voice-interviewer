using System.Runtime.CompilerServices;
using System.Text;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Domain.Sessions;
using VoiceInterviewer.Domain.Text;

namespace VoiceInterviewer.Application.Interviews;

internal static class QuestionStreamPipeline
{
    public static readonly VoiceProfile DefaultVoice = new("en-AU-WilliamNeural");

    // Maps the Interviewer Persona setup field (see StartInterviewCommand) to a distinct Azure
    // neural voice so each persona actually sounds different, not just phrased different by the
    // brain's system prompt. Deliberately a small fixed table, not user-configurable — matches the
    // fixed set of persona options already offered on the setup screen. An unrecognized or absent
    // persona falls back to DefaultVoice, preserving existing behavior for sessions that don't set one.
    private static readonly Dictionary<string, VoiceProfile> PersonaVoices = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Friendly Coach"] = DefaultVoice,
        ["Formal Panel"] = new VoiceProfile("en-GB-RyanNeural"),
        ["Rapid-fire Technical"] = new VoiceProfile("en-US-GuyNeural"),
    };

    public static VoiceProfile ResolveVoice(string? interviewerPersona) =>
        interviewerPersona is not null && PersonaVoices.TryGetValue(interviewerPersona, out var voice)
            ? voice
            : DefaultVoice;

    // Shared tail once an answer (typed or spoken) is known and already recorded via
    // session.SubmitTurn(...): stream the next question (text + audio) if the plan isn't complete,
    // then advance/save either way. Used by both SubmitTurnCommandHandler and
    // SubmitSpokenTurnCommandHandler so the two input modes don't duplicate this logic.
    public static async IAsyncEnumerable<InterviewStreamChunk> AdvanceAfterAnswer(
        InterviewSession session,
        string answer,
        IInterviewerBrain brain,
        ITextToSpeech tts,
        IInterviewSessionStore store,
        [EnumeratorCancellation] CancellationToken ct)
    {
        if (session.Plan.IsComplete)
        {
            await store.SaveAsync(session, ct);
            yield break;
        }

        var buffer = new StringBuilder();
        var voice = ResolveVoice(session.InterviewerPersona);
        await foreach (var chunk in StreamWithAudio(brain.NextQuestionAsync(session, answer, ct), tts, voice, buffer, ct))
        {
            yield return chunk;
        }

        session.AdvanceToNextQuestion(buffer.ToString());
        await store.SaveAsync(session, ct);
    }

    public static async IAsyncEnumerable<InterviewStreamChunk> StreamWithAudio(
        IAsyncEnumerable<string> brainTokens,
        ITextToSpeech tts,
        VoiceProfile voice,
        StringBuilder textBuffer,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var chunker = new SentenceChunker();

        await foreach (var token in brainTokens.WithCancellation(ct))
        {
            textBuffer.Append(token);
            yield return new InterviewStreamChunk(token, null);

            foreach (var sentence in chunker.Feed(token))
            {
                yield return new InterviewStreamChunk(null, await SynthesizeSentenceAsync(tts, voice, sentence, ct));
            }
        }

        var trailing = chunker.Flush();
        if (trailing is not null)
        {
            yield return new InterviewStreamChunk(null, await SynthesizeSentenceAsync(tts, voice, trailing, ct));
        }
    }

    private static async Task<byte[]> SynthesizeSentenceAsync(
        ITextToSpeech tts, VoiceProfile voice, string sentence, CancellationToken ct)
    {
        using var pcm = new MemoryStream();
        await foreach (var chunk in tts.SynthesizeAsync(sentence, voice, ct))
        {
            pcm.Write(chunk);
        }

        return WrapAsWavFile(pcm.ToArray());
    }

    // AzureNeuralTextToSpeech yields headerless raw 24kHz/16-bit/mono PCM. Wrapping it here, only
    // once the full sentence's byte count is known, guarantees a WAV header with a correct data
    // length — a streaming synthesis result can't provide that up front (see the adapter's comment).
    private static byte[] WrapAsWavFile(byte[] pcmData)
    {
        const int sampleRate = 24000;
        const short channels = 1;
        const short bitsPerSample = 16;
        const short blockAlign = channels * bitsPerSample / 8;
        const int byteRate = sampleRate * blockAlign;

        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("RIFF"u8);
            writer.Write(36 + pcmData.Length);
            writer.Write("WAVE"u8);
            writer.Write("fmt "u8);
            writer.Write(16);
            writer.Write((short)1); // PCM
            writer.Write(channels);
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write(blockAlign);
            writer.Write(bitsPerSample);
            writer.Write("data"u8);
            writer.Write(pcmData.Length);
            writer.Write(pcmData);
        }

        return stream.ToArray();
    }
}
