using System.Text.Json;
using Azure.Storage.Blobs;
using VoiceInterviewer.Application.Abstractions;
using VoiceInterviewer.Domain.Sessions;

namespace VoiceInterviewer.Infrastructure.Persistence;

public sealed class BlobInterviewSessionStore(BlobContainerClient containerClient) : IInterviewSessionStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<InterviewSession?> FindAsync(Guid sessionId, CancellationToken ct)
    {
        var blob = containerClient.GetBlobClient(BlobName(sessionId));
        if (!await blob.ExistsAsync(ct))
        {
            return null;
        }

        var download = await blob.DownloadContentAsync(ct);
        var snapshot = download.Value.Content.ToObjectFromJson<SessionSnapshot>(JsonOptions)
            ?? throw new InvalidOperationException($"Session blob for {sessionId} deserialized to null.");

        return SessionSnapshotMapper.FromSnapshot(snapshot);
    }

    public async Task SaveAsync(InterviewSession session, CancellationToken ct)
    {
        var snapshot = SessionSnapshotMapper.ToSnapshot(session);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(snapshot, JsonOptions);

        var blob = containerClient.GetBlobClient(BlobName(session.Id));
        using var stream = new MemoryStream(bytes);
        await blob.UploadAsync(stream, overwrite: true, ct);
    }

    // Downloads and deserializes every session blob to list them — simplest option and fully
    // adequate at this project's real scale (a personal demo, dozens of sessions), not a
    // metadata-indexed shortcut. Revisit only if the container ever grows large enough to matter.
    public async Task<IReadOnlyList<InterviewSession>> ListAsync(CancellationToken ct)
    {
        var sessions = new List<InterviewSession>();

        await foreach (var blobItem in containerClient.GetBlobsAsync(cancellationToken: ct))
        {
            var blob = containerClient.GetBlobClient(blobItem.Name);
            var download = await blob.DownloadContentAsync(ct);
            var snapshot = download.Value.Content.ToObjectFromJson<SessionSnapshot>(JsonOptions)
                ?? throw new InvalidOperationException($"Session blob '{blobItem.Name}' deserialized to null.");

            sessions.Add(SessionSnapshotMapper.FromSnapshot(snapshot));
        }

        return sessions;
    }

    private static string BlobName(Guid sessionId) => $"{sessionId}.json";
}
