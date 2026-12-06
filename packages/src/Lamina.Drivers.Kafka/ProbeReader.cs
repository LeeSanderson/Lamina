using System.Diagnostics.CodeAnalysis;
using Confluent.Kafka;

namespace Lamina.Drivers.Kafka;

// The probe's one consumer: manual Assign from the end offsets taken at run start, a random group.id, auto-commit off and
// "earliest". Never Offset.End or "latest": both resolve lazily and lose records produced straight after (#54).
[SuppressMessage("Major Code Smell", "S2221:Exception should not be caught", Justification = "Whatever stops the reader is kept and rethrown from every later ExpectAsync.")]
internal sealed class ProbeReader : IAsyncDisposable
{
    private readonly IConsumer<string?, byte[]> _consumer;
    private readonly KafkaProbe _probe;
    private readonly CancellationTokenSource _stopping = new();
    private readonly Task _loop;

    private ProbeReader(IConsumer<string?, byte[]> consumer, KafkaProbe probe)
    {
        _consumer = consumer;
        _probe = probe;
        _loop = Task.Factory.StartNew(Read, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    internal static Task<ProbeReader> StartAsync(string bootstrapServers, KafkaProbe probe, TimeSpan timeout, CancellationToken ct) =>
        Task.Run(() => Start(bootstrapServers, probe, timeout), ct);

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync().ConfigureAwait(false);
        await _loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _consumer.Close();
        _consumer.Dispose();
        _stopping.Dispose();
    }

    private static ProbeReader Start(string bootstrapServers, KafkaProbe probe, TimeSpan timeout)
    {
        var partitions = ProbedPartitions(bootstrapServers, probe.Topics, timeout);
        var consumer = new ConsumerBuilder<string?, byte[]>(new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = $"lamina-probe-{Guid.NewGuid():N}",
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false,
            AutoOffsetReset = AutoOffsetReset.Earliest,
        })
            .SetErrorHandler((_, error) =>
            {
                if (error.IsFatal)
                {
                    probe.Fail(new KafkaException(error));
                }
            })
            .Build();
        try
        {
            consumer.Assign(partitions.Select(p => new TopicPartitionOffset(p, consumer.QueryWatermarkOffsets(p, timeout).High)).ToList());
            return new ProbeReader(consumer, probe);
        }
        catch
        {
            consumer.Dispose();
            throw;
        }
    }

    private static List<TopicPartition> ProbedPartitions(string bootstrapServers, IReadOnlyCollection<string> probed, TimeSpan timeout)
    {
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = bootstrapServers }).Build();
        var existing = admin.GetMetadata(timeout).Topics
            .Where(topic => topic.Error.Code == ErrorCode.NoError)
            .ToDictionary(topic => topic.Topic, StringComparer.Ordinal);
        var missing = probed.Where(topic => !existing.ContainsKey(topic)).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"The suite probes Kafka topics that don't exist: {string.Join(", ", missing)}. Create them before the SUT starts, " +
                "in the AppHost step that creates topics, or remove them from AddKafka's Probe(...).");
        }

        return [.. probed.SelectMany(topic => existing[topic].Partitions.Select(p => new TopicPartition(topic, new Partition(p.PartitionId))))];
    }

    private void Read()
    {
        try
        {
            while (!_stopping.IsCancellationRequested)
            {
                ReadOne();
            }
        }
        catch (Exception error) when (!IsRunEnding(error))
        {
            _probe.Fail(error);
        }
    }

    private bool IsRunEnding(Exception error) => error is OperationCanceledException && _stopping.IsCancellationRequested;

    private void ReadOne()
    {
        try
        {
            if (_consumer.Consume(_stopping.Token) is { Message: not null } result)
            {
                _probe.Accept(result);
            }
        }
        catch (ConsumeException error) when (!error.Error.IsFatal)
        {
            // A record-level error, such as one bad record: the reader carries on with the next.
        }
    }
}
