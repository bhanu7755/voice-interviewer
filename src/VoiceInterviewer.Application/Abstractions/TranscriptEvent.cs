namespace VoiceInterviewer.Application.Abstractions;

public sealed record TranscriptEvent(string Text, bool IsFinal, double SilenceMs);
