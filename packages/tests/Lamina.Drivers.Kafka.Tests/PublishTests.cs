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

    [Theory]
    [InlineData("baggage")]
    [InlineData("Baggage")]
    public async Task ACallersBaggageHeaderIsRefusedSinceThePublishWritesTheSpecsOwn(string header)
    {
        await using var run = await KafkaSuite.StartAsync(_ => { });
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        var kafka = spec.Services.GetRequiredService<SutKafka>();
        var headers = new Dictionary<string, string>(StringComparer.Ordinal) { [header] = "lamina.test=someone-else" };

        var error = Should.Throw<ArgumentException>(() => { _ = kafka.PublishAsync("orders", "order-1", new Order(10), headers, at: null); });

        error.Message.ShouldStartWith(
            $"The '{header}' header is written by PublishAsync, carrying the spec's test ID only, so it can't be passed in headers.");
    }

    [Fact]
    public async Task AnOccurredAtHeaderAlongsideAtIsRefusedSinceAtWritesIt()
    {
        await using var run = await KafkaSuite.StartAsync(_ => { });
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        var kafka = spec.Services.GetRequiredService<SutKafka>();
        var headers = new Dictionary<string, string>(StringComparer.Ordinal) { ["occurred-at"] = "2026-12-05T09:00:00.0000000+00:00" };

        var error = Should.Throw<ArgumentException>(() => { _ = kafka.PublishAsync("orders", "order-1", new Order(10), headers, DateTimeOffset.UnixEpoch); });

        error.Message.ShouldStartWith("The 'occurred-at' header is written from at:, so pass the time once, as at: or as the header.");
    }
}
