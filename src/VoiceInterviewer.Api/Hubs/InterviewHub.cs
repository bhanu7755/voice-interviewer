using System.Threading.Channels;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Application.Interviews;
using VoiceInterviewer.Domain.Preparation;
using VoiceInterviewer.Domain.Scoring;

namespace VoiceInterviewer.Api.Hubs;

public sealed class InterviewHub(IMediator mediator) : Hub
{
    public IAsyncEnumerable<InterviewStreamChunk> StartInterview(
        Guid sessionId,
        string jobDescription,
        string? candidateName,
        int? targetQuestionCount,
        string? roleTitle,
        string? seniorityLevel,
        string? interviewerPersona,
        CancellationToken ct) =>
        mediator.CreateStream(
            new StartInterviewCommand(
                sessionId, jobDescription, candidateName, targetQuestionCount,
                roleTitle, seniorityLevel, interviewerPersona),
            ct);

    public IAsyncEnumerable<InterviewStreamChunk> SubmitTurn(Guid sessionId, string answer, CancellationToken ct) =>
        mediator.CreateStream(new SubmitTurnCommand(sessionId, answer, DateTimeOffset.UtcNow), ct);

    // ChannelReader<AudioFrame> makes this a client-to-server stream too — bidirectional: the
    // browser uploads mic audio frames while this same call streams back interim/final transcript
    // captions and, once an answer is finalized, the next question's text + audio.
    public IAsyncEnumerable<InterviewStreamChunk> SubmitSpokenTurn(
        Guid sessionId, ChannelReader<AudioFrame> audioIn, CancellationToken ct) =>
        mediator.CreateStream(new SubmitSpokenTurnCommand(sessionId, audioIn), ct);

    // Unlike the streaming methods above, SignalR does not auto-supply a trailing
    // CancellationToken parameter for a plain Task<T>-returning hub method invoked via
    // hub.invoke() — it would count as a required client argument instead. Context.ConnectionAborted
    // is the standard way to get a token tied to the connection for non-streaming methods.
    public Task<Debrief> CompleteInterview(Guid sessionId) =>
        mediator.Send(new CompleteInterviewCommand(sessionId, DateTimeOffset.UtcNow), Context.ConnectionAborted);

    public Task<IReadOnlyList<PrepTopic>> GetPrepTopics(string jobDescription) =>
        mediator.Send(new GetPrepTopicsQuery(jobDescription), Context.ConnectionAborted);

    public Task<IReadOnlyList<PracticeQuestion>> GetPracticeQuestions(
        string jobDescription,
        string? roleTitle,
        string? seniorityLevel,
        string? topic,
        string[] alreadyAskedQuestions) =>
        mediator.Send(
            new GetPracticeQuestionsQuery(jobDescription, roleTitle, seniorityLevel, topic, alreadyAskedQuestions),
            Context.ConnectionAborted);

    public Task<IReadOnlyList<InterviewSummary>> GetInterviewHistory() =>
        mediator.Send(new GetInterviewHistoryQuery(), Context.ConnectionAborted);

    public Task<InterviewDetails> GetInterviewDetails(Guid sessionId) =>
        mediator.Send(new GetInterviewDetailsQuery(sessionId), Context.ConnectionAborted);
}
