using Lamina.Drivers.Kafka;

namespace Lamina.Kafka.IntegrationTests;

public sealed class RunStartTests
{
    [Fact]
    public async Task NothingProducedStraightAfterRunStartIsLost()
    {
        await using var run = await new KafkaSuite("probe.events").StartAsync(TestContext.Current.CancellationToken);
        await using var spec = run.CreateScope(channel: null, specName: "snapshot");
        using var producer = RawClients.Producer(run.Sut.ConnectionString("kafka"));

        for (var total = 1; total <= 20; total++)
        {
            await producer.ProduceAsync("probe.events", $"order-{total}", $$"""{"total":{{total}}}""", spec.TestId);
        }

        var kafka = spec.Services.GetRequiredService<SutKafka>();
        for (var total = 1; total <= 20; total++)
        {
            var expected = total;
            await kafka.ExpectAsync<Order>("probe.events", r => r.Value.Total == expected, TimeSpan.FromSeconds(20), $"order {expected} is emitted");
        }
    }

    [Fact]
    public async Task AProbedTopicThatDoesNotExistFailsTheRunAtStartNamingIt()
    {
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            new KafkaSuite("probe.events", "no.such.topic").StartAsync(TestContext.Current.CancellationToken));

        error.Message.ShouldStartWith("The suite probes Kafka topics that don't exist: no.such.topic.");
    }
}
