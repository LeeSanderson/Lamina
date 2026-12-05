using System.Diagnostics;
using System.Text;
using Confluent.Kafka;

namespace Lamina.Runtime.Kafka;

/// <summary>
/// Carries the Lamina test context across Kafka in a message's headers.
/// </summary>
public static class LaminaKafkaHeaders
{
    private const string BaggageHeader = "baggage";
    private const string TraceParentHeader = "traceparent";
    private const string TraceStateHeader = "tracestate";

    private static readonly ActivitySource Source = new(LaminaRuntimeState.LoggerCategory);

    /// <summary>
    /// Makes the message's test context current until the result is disposed: call it before the handler runs, as
    /// <c>using var _ = result.Message.Headers.RestoreLaminaContext();</c>. It starts an <see cref="Activity"/> on the
    /// <c>Lamina.Runtime</c> source, parented from the <c>traceparent</c> header or as a root, then sets the test ID from the
    /// <c>baggage</c> headers in OpenTelemetry's <c>Baggage.Current</c> and on the activity, with a <c>TestId</c> log scope.
    /// A message with no test ID clears any context the consumer runs in. Does nothing when the runtime is disabled.
    /// </summary>
    public static IDisposable RestoreLaminaContext(this Headers headers)
    {
        ArgumentNullException.ThrowIfNull(headers);
        if (!LaminaRuntimeState.IsEnabled)
        {
            return Restored.Nothing;
        }

        var previousActivity = Activity.Current;
        var activity = StartActivity(headers);
        var testId = TestContextSnapshot.FromBaggage(string.Join(',', Values(headers, BaggageHeader))).TestId;
        return new Restored(previousActivity, activity, TestContextStores.Enter(testId, LaminaRuntimeState.CreateLogger()));
    }

    /// <summary>
    /// Adds a W3C <c>baggage</c> header carrying the current test ID, and nothing else, for a producer with no OpenTelemetry
    /// Kafka instrumentation, such as plain Confluent.Kafka. Don't use it with Aspire's Kafka producer, which already writes
    /// <c>baggage</c> and <c>traceparent</c>. Adds nothing when there's no test context or the runtime is disabled.
    /// </summary>
    public static Headers InjectLaminaContext(this Headers headers)
    {
        ArgumentNullException.ThrowIfNull(headers);
        var baggage = LaminaTestContext.Capture().ToBaggage();
        if (baggage.Length > 0)
        {
            headers.Add(BaggageHeader, Encoding.UTF8.GetBytes(baggage));
        }

        return headers;
    }

    // The message's trace is its own: with no traceparent it starts a root, never a child of whatever the consumer loop runs in.
    private static Activity? StartActivity(Headers headers)
    {
        var parent = ActivityContext.TryParse(LastValue(headers, TraceParentHeader), LastValue(headers, TraceStateHeader), out var remote)
            ? remote
            : default;
        var previous = Activity.Current;
        Activity.Current = null;
        var activity = Source.StartActivity("lamina.kafka.consume", ActivityKind.Consumer, parent);
        if (activity is null)
        {
            Activity.Current = previous;
        }

        return activity;
    }

    private static IEnumerable<string> Values(Headers headers, string key) =>
        headers.Where(header => string.Equals(header.Key, key, StringComparison.Ordinal)).Select(header => Encoding.UTF8.GetString(header.GetValueBytes()));

    private static string? LastValue(Headers headers, string key) =>
        headers.TryGetLastBytes(key, out var value) ? Encoding.UTF8.GetString(value) : null;

    private sealed class Restored(Activity? previousActivity, Activity? activity, IDisposable? context) : IDisposable
    {
        internal static readonly Restored Nothing = new(previousActivity: null, activity: null, context: null);

        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            context?.Dispose();
            if (activity is not null)
            {
                activity.Dispose();
                Activity.Current = previousActivity;
            }
        }
    }
}
