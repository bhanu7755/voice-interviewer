using System.Runtime.CompilerServices;
using System.Text;
using FluentValidation;
using MediatR;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Interviews;

public sealed class StartInterviewCommandHandler(
    IInterviewSessionStore store,
    IInterviewerBrain brain,
    ITextToSpeech tts,
    IValidator<StartInterviewCommand> validator) : IStreamRequestHandler<StartInterviewCommand, InterviewStreamChunk>
{
    public async IAsyncEnumerable<InterviewStreamChunk> Handle(
        StartInterviewCommand request, [EnumeratorCancellation] CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var plan = new QuestionPlan(request.TargetQuestionCount ?? QuestionPlan.DefaultQuestionCount);
        var session = InterviewSession.Create(
            request.SessionId, request.JobDescription, request.CandidateName, plan, DateTimeOffset.UtcNow,
            request.RoleTitle, request.SeniorityLevel, request.InterviewerPersona);

        var buffer = new StringBuilder();
        var voice = QuestionStreamPipeline.ResolveVoice(session.InterviewerPersona);

        // no prior answer for the opening question
        await foreach (var chunk in QuestionStreamPipeline.StreamWithAudio(
            brain.NextQuestionAsync(session, string.Empty, ct), tts, voice, buffer, ct))
        {
            yield return chunk;
        }

        session.Begin(buffer.ToString());
        await store.SaveAsync(session, ct);
    }
}
