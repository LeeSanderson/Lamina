using System.Diagnostics;

namespace Lamina.Runtime;

/// <summary>
/// A captured test context, carried with a piece of work and restored where the work is done. It round-trips as a W3C
/// baggage string, so a stored row can carry it.
/// </summary>
public sealed class TestContextSnapshot
{
    private const string HeaderName = "baggage";

    private static readonly DistributedContextPropagator W3C = DistributedContextPropagator.CreateW3CPropagator();

    private TestContextSnapshot(string? testId) => TestId = testId;

    /// <summary>
    /// Gets the snapshot of no context: restoring it changes nothing.
    /// </summary>
    public static TestContextSnapshot Empty { get; } = new(testId: null);

    /// <summary>
    /// Gets the captured test ID, or <see langword="null"/> when the snapshot is empty.
    /// </summary>
    public string? TestId { get; }

    public bool IsEmpty => TestId is null;

    /// <summary>
    /// Reads a snapshot from W3C baggage, such as a stored <see cref="ToBaggage"/> string or a <c>baggage</c> header. Baggage
    /// without a test ID is an empty snapshot.
    /// </summary>
    public static TestContextSnapshot FromBaggage(string? baggage)
    {
        if (string.IsNullOrWhiteSpace(baggage))
        {
            return Empty;
        }

        var testId = W3C.ExtractBaggage(baggage, GetHeader)?
            .FirstOrDefault(entry => string.Equals(entry.Key, TestContextStores.TestIdKey, StringComparison.Ordinal)).Value;
        return ForTestId(testId);
    }

    /// <summary>
    /// Writes the snapshot as W3C baggage, empty for an empty snapshot.
    /// </summary>
    public string ToBaggage() => TestId is null ? string.Empty : $"{TestContextStores.TestIdKey}={Uri.EscapeDataString(TestId)}";

    /// <summary>
    /// Makes this the current test context, in OpenTelemetry's <c>Baggage.Current</c> and on <see cref="Activity.Current"/>,
    /// with a <c>TestId</c> log scope, until the result is disposed, which puts back the previous context. Does nothing when the
    /// snapshot is empty or the runtime is disabled.
    /// </summary>
    public IDisposable Restore() =>
        TestId is null || !LaminaRuntimeState.IsEnabled ? NoContext.Instance : TestContextStores.Enter(TestId, LaminaRuntimeState.CreateLogger());

    public override string ToString() => ToBaggage();

    internal static TestContextSnapshot ForTestId(string? testId) => string.IsNullOrEmpty(testId) ? Empty : new(testId);

    private static void GetHeader(object? carrier, string fieldName, out string? fieldValue, out IEnumerable<string>? fieldValues)
    {
        fieldValues = null;
        fieldValue = string.Equals(fieldName, HeaderName, StringComparison.OrdinalIgnoreCase) && carrier is string header ? header : null;
    }

    private sealed class NoContext : IDisposable
    {
        internal static readonly NoContext Instance = new();

        public void Dispose()
        {
        }
    }
}
