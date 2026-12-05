using Lamina.Drivers.Kafka;
using Lamina.Sut.Aspire;

namespace Lamina.Kafka.IntegrationTests;

// The shared integration AppHost with its broker and relay.
internal sealed class KafkaSuite(params string[] probed) : LaminaSuite
{
    protected override string SettingsDirectory => AppContext.BaseDirectory;

    protected override void Configure(LaminaBuilder builder)
    {
        builder
            .UseSut(sut => sut.Aspire<Projects.Lamina_IntegrationTests_AppHost>("--with-kafka"))
            .AddChannel("api", isDefault: true)
            .AddKafka("kafka", k => k.Probe(probed));
    }
}

// One run for every test in a class: each starts the AppHost and its containers.
public sealed class KafkaRun : IAsyncLifetime
{
    private LaminaRun? _run;

    public LaminaRun Run => _run ?? throw new InvalidOperationException("The run hasn't started.");

    public string BootstrapServers => Run.Sut.ConnectionString("kafka");

    public async ValueTask InitializeAsync() =>
        _run = await new KafkaSuite("probe.events", "relay.out").StartAsync(TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (_run is not null)
        {
            await _run.DisposeAsync();
        }
    }
}
