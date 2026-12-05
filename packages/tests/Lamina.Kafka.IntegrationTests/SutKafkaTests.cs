using System.Text;
using Lamina.Drivers.Kafka;

namespace Lamina.Kafka.IntegrationTests;

public sealed class SutKafkaTests(KafkaRun kafka) : IClassFixture<KafkaRun>
{
    private static readonly TimeSpan Within = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task ExpectFindsWhatARawProducerEmittedForTheSpec()
    {
        await using var spec = kafka.Run.CreateScope(channel: null, specName: "expect");
        await using var other = kafka.Run.CreateScope(channel: null, specName: "other");
        using var producer = RawClients.Producer(kafka.BootstrapServers);
        await producer.ProduceAsync("probe.events", "order-1", """{"total":99}""", other.TestId);
        await producer.ProduceAsync("probe.events", "order-1", """{"total":10}""", spec.TestId);

        var record = await spec.Services.GetRequiredService<SutKafka>().ExpectAsync<Order>("probe.events", _ => true, Within, "the order is emitted");

        record.Value.ShouldBe(new Order(10));
        record.Key.ShouldBe("order-1");
    }

    [Fact]
    public async Task PublishReachesARawConsumerWithTheTestIdAndOccurredAt()
    {
        await using var spec = kafka.Run.CreateScope(channel: null, specName: "publish");
        var at = new DateTimeOffset(2024, 12, 5, 9, 30, 0, TimeSpan.FromHours(1));

        await spec.Services.GetRequiredService<SutKafka>().PublishAsync(
            "suite.out",
            spec.TestId,
            new Order(12.5m),
            new Dictionary<string, string>(StringComparer.Ordinal) { ["event-type"] = "OrderCompleted" },
            at);

        using var consumer = RawClients.ConsumerFromStart(kafka.BootstrapServers, "suite.out");
        var result = ConsumeUntil(consumer, r => r.Message.Key == spec.TestId);
        Encoding.UTF8.GetString(result.Message.Value).ShouldBe("""{"total":12.5}""");
        result.Message.Headers.Select(h => h.Key).ShouldBe(["event-type", "baggage", "occurred-at"]);
        result.Message.Headers.Text("event-type").ShouldBe("OrderCompleted");
        LaminaBaggage.TestId(result.Message.Headers.Text("baggage")).ShouldBe(spec.TestId);
        result.Message.Headers.Text("occurred-at").ShouldBe("2024-12-05T09:30:00.0000000+01:00");
    }

    [Fact]
    public async Task ARelayThatRestoresTheContextEmitsTheSpecsTestIdThroughAspiresProducer()
    {
        await using var spec = kafka.Run.CreateScope(channel: null, specName: "relay");
        var sut = spec.Services.GetRequiredService<SutKafka>();

        await sut.PublishAsync("relay.in", "order-7", new Order(7));
        var record = await sut.ExpectAsync<Order>("relay.out", r => r.Key == "order-7", Within, "the relay passes the order on");

        record.Value.ShouldBe(new Order(7));
        LaminaBaggage.TestId(record.Header("baggage")).ShouldBe(spec.TestId);
        record.Header("traceparent").ShouldNotBeNull();
    }

    private static Confluent.Kafka.ConsumeResult<string?, byte[]> ConsumeUntil(Confluent.Kafka.IConsumer<string?, byte[]> consumer, Func<Confluent.Kafka.ConsumeResult<string?, byte[]>, bool> found)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Within);
        while (true)
        {
            var result = consumer.Consume(timeout.Token);
            if (found(result))
            {
                return result;
            }
        }
    }
}

public sealed record Order(decimal Total);
