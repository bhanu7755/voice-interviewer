using System.Runtime.CompilerServices;
using FluentValidation;
using MediatR;
using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Application.Interviews;

public sealed class SubmitTurnCommandHandler(
    IInterviewSessionStore store,
    IInterviewerBrain brain,
    ITextToSpeech tts,
    IValidator<SubmitTurnCommand> validator) : IStreamRequestHandler<SubmitTurnCommand, InterviewStreamChunk>
{
    public async IAsyncEnumerable<InterviewStreamChunk> Handle(
        SubmitTurnCommand request, [EnumeratorCancellation] CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var session = await store.FindAsync(request.SessionId, ct)
            ?? throw new InterviewSessionNotFoundException(request.SessionId);

        session.SubmitTurn(request.Answer, request.AnsweredAt);

        await foreach (var chunk in QuestionStreamPipeline.AdvanceAfterAnswer(
            session, request.Answer, brain, tts, store, ct))
        {
            yield return chunk;
        }
    }
}
