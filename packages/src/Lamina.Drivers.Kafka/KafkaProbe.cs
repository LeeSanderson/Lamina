using System.Collections.Concurrent;
using System.Text;
using Confluent.Kafka;

namespace Lamina.Drivers.Kafka;

// The run's buffer of every record on the probed topics since run start, by the test ID in its baggage. The background reader
// feeds it; tests feed it directly.
internal sealed class KafkaProbe(IReadOnlyCollection<string> topics)
{
    private const string BaggageHeader = "baggage";

    private readonly ConcurrentDictionary<(string Topic, string TestId), ConcurrentQueue<ConsumeResult<string?, byte[]>>> _records = new();
    private readonly ConcurrentDictionary<string, int> _uncorrelated = new(StringComparer.Ordinal);
    private Exception? _fault;

    internal IReadOnlyCollection<string> Topics { get; } = topics;

    internal Exception? Fault => Volatile.Read(ref _fault);

    internal void Accept(ConsumeResult<string?, byte[]> result)
    {
        var baggage = result.Message.Headers?
            .Where(header => string.Equals(header.Key, BaggageHeader, StringComparison.Ordinal))
            .Select(header => Encoding.UTF8.GetString(header.GetValueBytes())) ?? [];
        if (LaminaBaggage.TestId(baggage) is { Length: > 0 } testId)
        {
            _records.GetOrAdd((result.Topic, testId), _ => new()).Enqueue(result);
        }
        else
        {
            _uncorrelated.AddOrUpdate(result.Topic, 1, (_, count) => count + 1);
        }
    }

    internal void Fail(Exception error) => Interlocked.CompareExchange(ref _fault, error, comparand: null);

    internal IReadOnlyList<ConsumeResult<string?, byte[]>> Records(string topic, string testId) =>
        _records.TryGetValue((topic, testId), out var records) ? [.. records] : [];

    internal int Uncorrelated(string topic) => _uncorrelated.GetValueOrDefault(topic);
}
