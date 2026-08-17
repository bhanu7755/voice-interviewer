namespace VoiceInterviewer.Application.Abstractions;

public sealed record VoiceProfile(string VoiceName, string Locale = "en-US", double Rate = 1.0, double Pitch = 1.0);
