using System.Globalization;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;

namespace Lamina.Drivers.Kafka;

/// <summary>
/// A spec's view of the SUT's Kafka: publish records the SUT reads, and find records it emitted, kept apart from other specs by
/// test ID. Registered by <see cref="LaminaBuilderKafkaExtensions.AddKafka(LaminaBuilder, string, Action{KafkaOptions})"/>, one per spec.
/// </summary>
public sealed class SutKafka
{
    private const string BaggageHeader = "baggage";

    private readonly string _connectionName;
    private readonly SpecScope _scope;
    private readonly Eventually _eventually;
    private readonly KafkaOptions _options;
    private readonly KafkaProbe _probe;
    private readonly KafkaConnection? _connection;

    internal SutKafka(string connectionName, SpecScope scope, Eventually eventually, KafkaOptions options, KafkaProbe probe, KafkaConnection? connection)
    {
        _connectionName = connectionName;
        _scope = scope;
        _eventually = eventually;
        _options = options;
        _probe = probe;
        _connection = connection;
    }

    /// <summary>
    /// Publishes <paramref name="message"/> as JSON, with the registered options, carrying the spec's test ID in a W3C
    /// <c>baggage</c> header. A probed topic throws.
    /// </summary>
    public Task PublishAsync<T>(string topic, string? key, T message) => PublishAsync(topic, key, message, headers: null, at: null);

    /// <summary>
    /// Publishes <paramref name="message"/> as JSON, with the registered options. See the raw overload for the headers.
    /// </summary>
    public Task PublishAsync<T>(string topic, string? key, T message, IReadOnlyDictionary<string, string>? headers, DateTimeOffset? at) =>
        PublishAsync(topic, key, new ReadOnlyMemory<byte>(JsonSerializer.SerializeToUtf8Bytes(message, _options.Json)), headers, at);

    /// <summary>
    /// Publishes the raw bytes <paramref name="message"/>, carrying the spec's test ID in a W3C <c>baggage</c> header. A probed topic throws.
    /// </summary>
    public Task PublishAsync(string topic, string? key, ReadOnlyMemory<byte> message) => PublishAsync(topic, key, message, headers: null, at: null);

    /// <summary>
    /// Publishes the raw bytes <paramref name="message"/> and waits for the broker to acknowledge it. The record carries
    /// <paramref name="headers"/>, then a W3C <c>baggage</c> header with the spec's test ID only, then, when <paramref name="at"/>
    /// is given, the <c>occurred-at</c> header in ISO 8601. The broker timestamp is never backdated. A probed topic throws, and
    /// so do <paramref name="headers"/> holding <c>baggage</c>, or <c>occurred-at</c> when <paramref name="at"/> is given.
    /// </summary>
    public Task PublishAsync(string topic, string? key, ReadOnlyMemory<byte> message, IReadOnlyDictionary<string, string>? headers, DateTimeOffset? at)
    {
        ArgumentException.ThrowIfNullOrEmpty(topic);
        if (_probe.Topics.Contains(topic, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                $"Can't publish to '{topic}': the suite probes it, so the spec's own records would match its probe. " +
                "Publish to the topics the SUT reads, and probe the ones it writes.");
        }

        var callerHeaders = headers ?? new Dictionary<string, string>(StringComparer.Ordinal);
        ThrowIfWrittenByPublish(callerHeaders, at);
        var connection = _connection ?? throw new InvalidOperationException($"The Kafka connection '{_connectionName}' isn't started.");
        var record = new Message<string?, byte[]> { Key = key, Value = message.ToArray(), Headers = [] };
        foreach (var (name, value) in callerHeaders)
        {
            record.Headers.Add(name, Encoding.UTF8.GetBytes(value));
        }

        record.Headers.Add(BaggageHeader, Encoding.UTF8.GetBytes($"{LaminaBaggage.TestIdKey}={Uri.EscapeDataString(_scope.TestId)}"));
        if (at is { } occurredAt)
        {
            record.Headers.Add(_options.OccurredAtHeader, Encoding.UTF8.GetBytes(occurredAt.ToString("O", CultureInfo.InvariantCulture)));
        }

        return connection.ProduceAsync(topic, record);
    }

    /// <summary>
    /// Waits, through <see cref="Eventually"/>, for a record on <paramref name="topic"/> that carries the spec's test ID, is a
    /// <typeparamref name="T"/> as JSON with the registered options, and satisfies <paramref name="match"/>, and returns it.
    /// On timeout the failure lists this spec's records on the topic and why each didn't match. An undeclared topic throws at once.
    /// </summary>
    public Task<KafkaRecord<T>> ExpectAsync<T>(string topic, Func<KafkaRecord<T>, bool> match, TimeSpan within, string because)
    {
        ArgumentException.ThrowIfNullOrEmpty(topic);
        ArgumentNullException.ThrowIfNull(match);
        if (!_probe.Topics.Contains(topic, StringComparer.Ordinal))
        {
            var probed = _probe.Topics.Count == 0 ? "none" : string.Join(", ", _probe.Topics);
            throw new InvalidOperationException(
                $"'{topic}' isn't a probed topic. Declare it in the suite's Configure, as AddKafka(\"{_connectionName}\", k => k.Probe(\"{topic}\")). Probed: {probed}.");
        }

        ThrowIfFaulted();
        return PollAsync(topic, match, within, because, bytes => JsonSerializer.Deserialize<T>(bytes.Span, _options.Json) ?? throw new JsonException("The value is JSON null."));
    }

    private void ThrowIfWrittenByPublish(IReadOnlyDictionary<string, string> headers, DateTimeOffset? at)
    {
        if (headers.Keys.FirstOrDefault(name => string.Equals(name, BaggageHeader, StringComparison.OrdinalIgnoreCase)) is { } baggage)
        {
            throw new ArgumentException(
                $"The '{baggage}' header is written by PublishAsync, carrying the spec's test ID only, so it can't be passed in headers.",
                nameof(headers));
        }

        if (at is not null && headers.Keys.FirstOrDefault(name => string.Equals(name, _options.OccurredAtHeader, StringComparison.OrdinalIgnoreCase)) is { } occurredAt)
        {
            throw new ArgumentException(
                $"The '{occurredAt}' header is written from at:, so pass the time once, as at: or as the header.",
                nameof(headers));
        }
    }

    private async Task<KafkaRecord<T>> PollAsync<T>(string topic, Func<KafkaRecord<T>, bool> match, TimeSpan within, string because, Func<ReadOnlyMemory<byte>, T> deserialise)
    {
        var last = ProbeSearch<T>.Empty;
        try
        {
            await _eventually.Until(
                () =>
                {
                    ThrowIfFaulted();
                    last = ProbeSearch<T>.Run(_probe, topic, _scope.TestId, deserialise, match);
                    return Task.FromResult(last.Summary);
                },
                _ => last.Found is not null,
                within,
                because).ConfigureAwait(false);
            return last.Found!;
        }
        catch (EventuallyFailedException timedOut)
        {
            ThrowIfFaulted();
            var diagnostics = _scope.Aliases.Annotate(last.Describe(topic, _scope.TestId, _probe.Uncorrelated(topic)));
            throw new EventuallyFailedException(timedOut.Message + Environment.NewLine + diagnostics, timedOut);
        }
    }

    private void ThrowIfFaulted()
    {
        if (_probe.Fault is { } fault)
        {
            throw new InvalidOperationException($"The Kafka probe stopped reading: {fault.Message}", fault);
        }
    }
}
