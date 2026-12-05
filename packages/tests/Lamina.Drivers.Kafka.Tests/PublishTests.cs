namespace Lamina.Drivers.Kafka.Tests;

public sealed class PublishTests
{
    [Fact]
    public async Task PublishingToAProbedTopicThrows()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders"));
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        var kafka = spec.Services.GetRequiredService<SutKafka>();

        var error = Should.Throw<InvalidOperationException>(() => { _ = kafka.PublishAsync("orders", "order-1", new Order(10)); });

        error.Message.ShouldBe(
            "Can't publish to 'orders': the suite probes it, so the spec's own records would match its probe. " +
            "Publish to the topics the SUT reads, and probe the ones it writes.");
    }
}
