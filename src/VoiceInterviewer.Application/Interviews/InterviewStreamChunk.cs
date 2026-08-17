using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Application.Interviews;

public sealed record InterviewStreamChunk(string? TextToken, byte[]? SentenceAudio, TranscriptEvent? Transcript = null);
