using System.Threading.Channels;
using MediatR;
using VoiceInterviewer.Application.Abstractions;

namespace VoiceInterviewer.Application.Interviews;

public sealed record SubmitSpokenTurnCommand(
    Guid SessionId,
    ChannelReader<AudioFrame> AudioIn) : IStreamRequest<InterviewStreamChunk>;
