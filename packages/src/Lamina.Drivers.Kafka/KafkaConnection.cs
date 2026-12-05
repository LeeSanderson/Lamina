using Confluent.Kafka;

namespace Lamina.Drivers.Kafka;

// The run's one probe reader and one producer, both started by the run-start hook and disposed when the run ends.
internal sealed class KafkaConnection(string connectionName, KafkaProbe probe, double timeoutMultiplier) : IRunStartHook, IAsyncDisposable
{
    private static readonly TimeSpan MetadataTimeout = TimeSpan.FromSeconds(10);

    private readonly CancellationTokenSource _stopping = new();
    private ProbeReader? _reader;
    private IProducer<string?, byte[]>? _producer;

    public Task OnRunStartAsync(ISystemUnderTest sut, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(sut);
        return StartAsync(sut.ConnectionString(connectionName), ct);
    }

    internal Task ProduceAsync(string topic, Message<string?, byte[]> message) =>
        (_producer ?? throw new InvalidOperationException("The Kafka producer isn't started: the run hasn't started."))
            .ProduceAsync(topic, message, _stopping.Token);

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync().ConfigureAwait(false);
        if (_reader is not null)
        {
            await _reader.DisposeAsync().ConfigureAwait(false);
        }

        _producer?.Dispose();
        _stopping.Dispose();
    }

    private async Task StartAsync(string bootstrapServers, CancellationToken ct)
    {
        if (probe.Topics.Count > 0)
        {
            _reader = await ProbeReader.StartAsync(bootstrapServers, probe, MetadataTimeout * timeoutMultiplier, ct).ConfigureAwait(false);
        }

        _producer = new ProducerBuilder<string?, byte[]>(new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true,
        }).Build();
    }
}
