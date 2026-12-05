using System.Collections.Concurrent;

namespace Lamina.Stubs.Oidc.Issuer;

// Every /authorize and /token attempt that can be tied to a test, kept for the run. It is evidence, so it is never cleaned.
internal sealed class Journal(TimeProvider time)
{
    private readonly ConcurrentDictionary<string, ConcurrentQueue<JournalEntry>> _byTest = new(StringComparer.Ordinal);

    internal void Record(string? testId, string endpoint, string? clientId, string? user, string outcome, string? detail)
    {
        if (testId is null)
        {
            return;
        }

        _byTest.GetOrAdd(testId, _ => new ConcurrentQueue<JournalEntry>())
            .Enqueue(new JournalEntry(time.GetUtcNow(), endpoint, clientId, user, outcome, detail));
    }

    internal IReadOnlyList<JournalEntry> For(string testId) =>
        _byTest.TryGetValue(testId, out var entries) ? [.. entries] : [];
}

internal sealed record JournalEntry(DateTimeOffset At, string Endpoint, string? ClientId, string? User, string Outcome, string? Detail);
