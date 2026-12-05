using System.Text;
using Confluent.Kafka;

namespace Lamina.Drivers.Kafka.Tests;

// A run with the probe registered but no broker: tests feed the probe's buffer directly, as its background reader would.
internal sealed class KafkaSuite(Action<KafkaOptions> configure) : LaminaSuite
{
    private static int _offset;

    public static Task<LaminaRun> StartAsync(Action<KafkaOptions> configure) =>
        new KafkaSuite(configure).StartAsync(TestContext.Current.CancellationToken);

    public static void Feed(SpecScope scope, string topic, string json, string? baggage, params (string Key, string Value)[] headers)
    {
        var message = new Message<string?, byte[]>
        {
            Key = "order-1",
            Value = Encoding.UTF8.GetBytes(json),
            Headers = [],
            Timestamp = new Timestamp(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero)),
        };
        foreach (var (key, value) in headers)
        {
            message.Headers.Add(key, Encoding.UTF8.GetBytes(value));
        }

        if (baggage is not null)
        {
            message.Headers.Add("baggage", Encoding.UTF8.GetBytes(baggage));
        }

        scope.Services.GetRequiredService<KafkaProbe>().Accept(new ConsumeResult<string?, byte[]>
        {
            Message = message,
            TopicPartitionOffset = new TopicPartitionOffset(topic, new Partition(0), new Offset(Interlocked.Increment(ref _offset))),
        });
    }

    protected override void Configure(LaminaBuilder builder)
    {
        builder
            .UseSut(sut => sut.AddProvider("fake", _ => new KafkaFakeSut()))
            .AddChannel("api", isDefault: true);
        builder.AddKafkaProbe("kafka", configure);
    }
}

internal sealed class KafkaFakeSut : ISystemUnderTest, ISutProvider
{
    public IReadOnlyDictionary<string, string> Metadata { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

    public IReadOnlyCollection<string> ConnectionStringNames => ["kafka"];

    public string ConnectionString(string name) => "localhost:9";

    public Uri Endpoint(string name) => throw new NotSupportedException();

    public Task<ISystemUnderTest> StartAsync(CancellationToken ct) => Task.FromResult<ISystemUnderTest>(this);

    public Task WaitUntilReadyAsync(CancellationToken ct) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
