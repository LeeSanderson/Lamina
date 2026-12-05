namespace Lamina.Drivers.Kafka;

/// <summary>
/// A record the SUT emitted, as <see cref="SutKafka"/>'s <c>ExpectAsync</c> found it.
/// </summary>
public sealed class KafkaRecord<T>
{
    internal KafkaRecord(string? key, T value, IReadOnlyList<KeyValuePair<string, string>> headers, int partition, long offset, DateTimeOffset timestamp)
    {
        Key = key;
        Value = value;
        Headers = headers;
        Partition = partition;
        Offset = offset;
        Timestamp = timestamp;
    }

    public string? Key { get; }

    public T Value { get; }

    /// <summary>
    /// Gets the record's headers in order, with values decoded as UTF-8.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> Headers { get; }

    public int Partition { get; }

    public long Offset { get; }

    /// <summary>
    /// Gets the broker timestamp. Lamina never sets it: a record's business time is in a header such as <c>occurred-at</c>.
    /// </summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>
    /// Returns the last value of the header <paramref name="name"/>, or <see langword="null"/> when the record doesn't have it.
    /// </summary>
    public string? Header(string name) =>
        Headers.LastOrDefault(header => string.Equals(header.Key, name, StringComparison.Ordinal)) is { Key: not null } found ? found.Value : null;
}
