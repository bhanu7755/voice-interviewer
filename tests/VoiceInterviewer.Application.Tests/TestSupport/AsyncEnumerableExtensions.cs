namespace VoiceInterviewer.Application.Tests.TestSupport;

internal static class AsyncEnumerableExtensions
{
    public static async Task<List<T>> ToListAsync<T>(this IAsyncEnumerable<T> source, CancellationToken ct = default)
    {
        var results = new List<T>();
        await foreach (var item in source.WithCancellation(ct))
        {
            results.Add(item);
        }

        return results;
    }
}
