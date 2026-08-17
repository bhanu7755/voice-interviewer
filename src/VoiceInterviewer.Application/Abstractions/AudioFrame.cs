namespace VoiceInterviewer.Application.Abstractions;

public readonly record struct AudioFrame(ReadOnlyMemory<byte> Pcm, long SequenceNumber, TimeSpan Timestamp);
