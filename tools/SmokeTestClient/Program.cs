using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using VoiceInterviewer.Domain.Scoring;

var hubUrl = args.Length > 0 ? args[0] : "http://localhost:5287/hubs/interview";

Console.WriteLine($"Connecting to {hubUrl} ...");

var connection = new HubConnectionBuilder()
    .WithUrl(hubUrl)
    .Build();

await connection.StartAsync();
Console.WriteLine("Connected.");

var sessionId = Guid.NewGuid();
const string jobDescription =
    "Senior .NET Engineer. Responsibilities: design and build backend services in C#/.NET, " +
    "work with SQL databases, collaborate with frontend and product teams, mentor junior engineers.";

Console.WriteLine();
Console.WriteLine("=== StartInterview ===");
Console.Write("Q1: ");
await foreach (var chunk in connection.StreamAsync<InterviewStreamChunk>(
    "StartInterview", sessionId, jobDescription, "Jane Doe", 3))
{
    if (chunk.TextToken is not null)
    {
        Console.Write(chunk.TextToken);
    }

    if (chunk.SentenceAudio is not null)
    {
        Console.Write($" [audio: {chunk.SentenceAudio.Length} bytes]");
    }
}

Console.WriteLine();
Console.WriteLine();
Console.WriteLine("=== SubmitTurn ===");
const string sampleAnswer =
    "I've been working with C# and .NET for about six years, mostly building REST APIs and " +
    "background processing services. I'm comfortable with SQL Server and have led a small team " +
    "of two junior engineers on my current project.";
Console.Write("Q2: ");
await foreach (var chunk in connection.StreamAsync<InterviewStreamChunk>(
    "SubmitTurn", sessionId, sampleAnswer))
{
    if (chunk.TextToken is not null)
    {
        Console.Write(chunk.TextToken);
    }

    if (chunk.SentenceAudio is not null)
    {
        Console.Write($" [audio: {chunk.SentenceAudio.Length} bytes]");
    }
}

Console.WriteLine();
Console.WriteLine();
Console.WriteLine("=== CompleteInterview ===");
var debrief = await connection.InvokeAsync<Debrief>("CompleteInterview", sessionId);
Console.WriteLine(JsonSerializer.Serialize(debrief, new JsonSerializerOptions { WriteIndented = true }));

await connection.StopAsync();

// Local shape matching the wire contract by field name only — kept decoupled from Application
// (no new project reference), same black-box-test philosophy the React client already follows.
record InterviewStreamChunk(string? TextToken, byte[]? SentenceAudio);
