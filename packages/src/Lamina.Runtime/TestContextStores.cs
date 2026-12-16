using System.Collections;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OpenTelemetry;

namespace Lamina.Runtime;

internal static class TestContextStores
{
    internal const string TestIdKey = "lamina.test";

    internal static string? CurrentTestId() => Baggage.Current.GetBaggage(TestIdKey) ?? Activity.Current?.GetBaggageItem(TestIdKey);

    internal static IDisposable Enter(string? testId, ILogger? logger)
    {
        var previousBaggage = Baggage.Current;
        var activity = Activity.Current;
        var previousActivityTestId = activity?.GetBaggageItem(TestIdKey);
        Baggage.Current = testId is null ? previousBaggage.RemoveBaggage(TestIdKey) : previousBaggage.SetBaggage(TestIdKey, testId);
        activity?.SetBaggage(TestIdKey, testId);
        var logScope = testId is null ? null : logger?.BeginScope(new TestIdLogScope(testId));
        return new Entered(previousBaggage, activity, previousActivityTestId, logScope);
    }

    private sealed class Entered(Baggage previousBaggage, Activity? activity, string? previousActivityTestId, IDisposable? logScope) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            logScope?.Dispose();
            activity?.SetBaggage(TestIdKey, previousActivityTestId);
            Baggage.Current = previousBaggage;
        }
    }

    private sealed class TestIdLogScope(string testId) : IReadOnlyList<KeyValuePair<string, object?>>
    {
        public int Count => 1;

        public KeyValuePair<string, object?> this[int index] =>
            index == 0 ? new("TestId", testId) : throw new ArgumentOutOfRangeException(nameof(index));

        public IEnumerator<KeyValuePair<string, object?>> GetEnumerator()
        {
            yield return this[0];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString() => $"TestId:{testId}";
    }
}
