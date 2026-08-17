using Anthropic;
using Azure.Storage.Blobs;
using FluentValidation;
using VoiceInterviewer.Api.Hubs;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Infrastructure.Brain;
using VoiceInterviewer.Infrastructure.Persistence;
using VoiceInterviewer.Infrastructure.Speech;

var builder = WebApplication.CreateBuilder(args);

var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddSignalR(options => options.EnableDetailedErrors = builder.Environment.IsDevelopment());
builder.Services.AddCors(options => options.AddPolicy("Client", policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(StartInterviewCommand).Assembly));
builder.Services.AddValidatorsFromAssemblyContaining<StartInterviewCommandValidator>();

builder.Services.AddSingleton<ScoringService>();
builder.Services.AddSingleton(_ =>
{
    var connectionString = builder.Configuration["AzureStorage:ConnectionString"]
        ?? throw new InvalidOperationException("AzureStorage:ConnectionString is not configured.");
    var containerClient = new BlobContainerClient(connectionString, "interview-sessions");
    containerClient.CreateIfNotExists();
    return containerClient;
});
builder.Services.AddSingleton<IInterviewSessionStore, BlobInterviewSessionStore>();
builder.Services.AddSingleton(_ => new AnthropicClient
{
    ApiKey = builder.Configuration["Anthropic:ApiKey"],
});
builder.Services.AddSingleton<IInterviewerBrain, ClaudeInterviewerBrain>();
builder.Services.AddSingleton<ITextToSpeech>(_ => new AzureNeuralTextToSpeech(
    builder.Configuration["AzureSpeech:Key"]!, builder.Configuration["AzureSpeech:Region"]!));
builder.Services.AddSingleton<ISpeechToText>(_ => new AzureSpeechToText(
    builder.Configuration["AzureSpeech:Key"]!, builder.Configuration["AzureSpeech:Region"]!));

var app = builder.Build();

app.UseCors("Client");
app.MapHub<InterviewHub>("/hubs/interview");

app.Run();
