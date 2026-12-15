using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

/// <summary>
/// Everything that belongs to one spec: its test ID, aliases, remembered state, channel and services.
/// </summary>
public sealed class SpecScope : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, object> _remembered = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> _footerNotes = new();
    private readonly ConcurrentQueue<IFailureEvidence> _evidence = new();
    private readonly AsyncServiceScope _services;
    private int _disposed;

    internal SpecScope(string testId, string channel, string specName, AsyncServiceScope services)
    {
        TestId = testId;
        Channel = channel;
        SpecName = specName;
        Aliases = new Aliases(testId);
        _services = services;
    }

    public string TestId { get; }

    public string Channel { get; }

    public string SpecName { get; }

    public Aliases Aliases { get; }

    /// <summary>
    /// Gets the spec's own DI scope: scoped services such as DSLs are one instance per spec.
    /// </summary>
    public IServiceProvider Services => _services.ServiceProvider;

    /// <summary>
    /// Gets one line naming the test ID, the channel, the aliases in play, any driver fallbacks and any evidence that failed, for test output and failures.
    /// </summary>
    public string Summary
    {
        get
        {
            var aliases = Aliases.InPlay();
            var described = aliases.Count == 0 ? "none" : string.Join(", ", aliases.Select(a => $"{a.Key} -> {a.Value}"));
            return $"Test {TestId} on '{Channel}' · aliases: {described}" + string.Concat(_footerNotes.Select(note => $" · {note}"));
        }
    }

    public void Remember<T>(Key<T> key, T value)
        where T : notnull =>
        _remembered[key.Name] = value;

    public T Recall<T>(Key<T> key)
        where T : notnull =>
        _remembered.TryGetValue(key.Name, out var value)
            ? Typed(key, value)
            : throw new InvalidOperationException($"Nothing is remembered as '{key.Name}' in this spec.");

    public T Recall<T>(Key<T> key, T orDefault)
        where T : notnull =>
        _remembered.TryGetValue(key.Name, out var value) ? Typed(key, value) : orDefault;

    /// <summary>
    /// Adds <paramref name="note"/>, such as <c>page: /orders/7</c>, to the end of <see cref="Summary"/>. An evidence source
    /// calls it while collecting, because the adapter writes the footer after collecting.
    /// </summary>
    public void AddFooterNote(string note)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(note);
        _footerNotes.Enqueue(note);
    }

    internal void NoteFallback(string fallback) => AddFooterNote($"fell back: {fallback}");

    /// <summary>
    /// Adds <paramref name="source"/> to the evidence collected if this spec fails. Enlisting the same source twice asks it once.
    /// </summary>
    public void Enlist(IFailureEvidence source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _evidence.Enqueue(source);
    }

    /// <summary>
    /// Asks every enlisted source, and every scoped <see cref="IFailureEvidence"/> service, to report to <paramref name="sink"/>,
    /// in that order. A source that throws adds a line to <see cref="Summary"/> instead, and the others still report. The test
    /// framework adapter calls this once a spec has failed, before it writes the footer and disposes the scope.
    /// </summary>
    [SuppressMessage("Major Code Smell", "S2221:Exception should not be caught", Justification = "Whatever a source throws becomes a footer line, so it can't hide the spec's own failure.")]
    public async Task CollectEvidenceAsync(IEvidenceSink sink)
    {
        var asked = new HashSet<IFailureEvidence>(ReferenceEqualityComparer.Instance);
        foreach (var source in _evidence.Concat(Services.GetServices<IFailureEvidence>()).Where(asked.Add))
        {
            try
            {
                await source.CollectAsync(sink).ConfigureAwait(false);
            }
            catch (Exception error)
            {
                _footerNotes.Enqueue($"evidence from {source.GetType().Name} failed: {error.Message}");
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        // The DI scope tracks this object too, so disposing the DI scope calls back in here.
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            await _services.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static T Typed<T>(Key<T> key, object value)
        where T : notnull =>
        value is T typed
            ? typed
            : throw new InvalidOperationException($"'{key.Name}' holds a {value.GetType().Name}, not a {typeof(T).Name}.");
}
