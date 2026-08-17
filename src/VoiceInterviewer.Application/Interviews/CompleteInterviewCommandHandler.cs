using FluentValidation;
using MediatR;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Domain.Scoring;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Application.Interviews;

public sealed class CompleteInterviewCommandHandler(
    IInterviewSessionStore store,
    IInterviewerBrain brain,
    ScoringService scoringService,
    IValidator<CompleteInterviewCommand> validator) : IRequestHandler<CompleteInterviewCommand, Debrief>
{
    public async Task<Debrief> Handle(CompleteInterviewCommand request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var session = await store.FindAsync(request.SessionId, ct)
            ?? throw new InterviewSessionNotFoundException(request.SessionId);

        // Checked up front, before the (slow, costly) brain call — deliberately NOT mutated yet.
        // Calling session.RequestCompletion() before scoring, then having brain.ScoreAsync throw
        // (e.g. Claude occasionally returns malformed JSON), used to leave the session stuck in
        // Completing permanently: IInterviewSessionStore holds this same object reference, so the
        // mutation stuck even though the overall command failed, and every retry then failed
        // immediately with an invalid-transition error instead of actually retrying scoring
        // (observed live). Only mutating domain state after scoring succeeds keeps a failed
        // attempt cleanly retryable from the client.
        if (session.State != SessionState.InProgress)
        {
            throw new InvalidSessionStateTransitionException(session.State, SessionState.Completing);
        }

        // Only SkillScores + OverallSummary from the brain's Debrief are trusted; the
        // remaining aggregate fields are recomputed deterministically by ScoringService.
        var rawBrainOutput = await brain.ScoreAsync(session, ct);
        var debrief = scoringService.BuildDebrief(
            session, rawBrainOutput.SkillScores, rawBrainOutput.OverallSummary,
            rawBrainOutput.AnswerCoaching, request.CompletedAt);

        session.RequestCompletion();
        session.CompleteWithDebrief(debrief, request.CompletedAt);
        await store.SaveAsync(session, ct);

        return debrief;
    }
}
