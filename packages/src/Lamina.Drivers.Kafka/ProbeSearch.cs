using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Confluent.Kafka;

namespace Lamina.Drivers.Kafka;

// One look at a spec's slice of the probe's buffer: the first record that is a T and matches, and why each one before it didn't.
[SuppressMessage("Major Code Smell", "S2221:Exception should not be caught", Justification = "Whatever a deserialiser or match throws is why that record didn't match.")]
internal sealed class ProbeSearch<T>
{
    private const int MaxRenderedValueLength = 200;

    private readonly List<(ConsumeResult<string?, byte[]> Result, string Why)> _misses = [];

    private ProbeSearch()
    {
    }

    internal KafkaRecord<T>? Found { get; private set; }

    internal string Summary => $"{_misses.Count} record(s) for this test, none matched";

    internal static ProbeSearch<T> Empty { get; } = new();

    internal static ProbeSearch<T> Run(KafkaProbe probe, string topic, string testId, Func<ReadOnlyMemory<byte>, T> read, Func<KafkaRecord<T>, bool> match)
    {
        var search = new ProbeSearch<T>();
        _ = probe.Records(topic, testId).Any(result => search.Matches(result, read, match));
        return search;
    }

    internal string Describe(string topic, string testId, int uncorrelated)
    {
        var text = new StringBuilder();
        if (_misses.Count == 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"No records on '{topic}' carry test ID {testId}.");
        }
        else
        {
            text.Append(CultureInfo.InvariantCulture, $"Records on '{topic}' for test ID {testId}, oldest first:");
            foreach (var (result, why) in _misses)
            {
                var headers = string.Join(", ", HeadersOf(result).Select(h => $"{h.Key}={h.Value}"));
                text.AppendLine().Append(
                    CultureInfo.InvariantCulture,
                    $"  {result.Partition.Value}:{result.Offset.Value} key {result.Message.Key ?? "null"} [{headers}] {Rendered(result.Message.Value)}: {why}");
            }
        }

        if (uncorrelated > 0)
        {
            text.AppendLine().Append(
                CultureInfo.InvariantCulture,
                $"{uncorrelated} records arrived on '{topic}' since run start with no {LaminaBaggage.TestIdKey} baggage: correlation may have been lost before produce (Plan.md §6.8, Baggage.Current).");
        }

        return text.ToString();
    }

    private bool Matches(ConsumeResult<string?, byte[]> result, Func<ReadOnlyMemory<byte>, T> read, Func<KafkaRecord<T>, bool> match)
    {
        T value;
        try
        {
            value = read(result.Message.Value);
        }
        catch (Exception error)
        {
            _misses.Add((result, $"not a {typeof(T).Name}: {OneLine(error.Message)}"));
            return false;
        }

        var record = new KafkaRecord<T>(result.Message.Key, value, HeadersOf(result), result.Partition.Value, result.Offset.Value, result.Message.Timestamp.UtcDateTime);
        try
        {
            if (match(record))
            {
                Found = record;
                return true;
            }

            _misses.Add((result, "didn't match"));
        }
        catch (Exception error)
        {
            _misses.Add((result, $"match threw {error.GetType().Name}: {OneLine(error.Message)}"));
        }

        return false;
    }

    private static List<KeyValuePair<string, string>> HeadersOf(ConsumeResult<string?, byte[]> result) =>
        result.Message.Headers?.Select(h => new KeyValuePair<string, string>(h.Key, Encoding.UTF8.GetString(h.GetValueBytes()))).ToList() ?? [];

    private static string Rendered(byte[]? value)
    {
        if (value is null)
        {
            return "null";
        }

        var text = Encoding.UTF8.GetString(value);
        return text.Length <= MaxRenderedValueLength ? text : string.Concat(text.AsSpan(0, MaxRenderedValueLength), "…");
    }

    private static string OneLine(string text) =>
        string.Join(' ', text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
}
