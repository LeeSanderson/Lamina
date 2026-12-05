namespace Lamina.Drivers.Kafka.Tests;

public sealed class ExpectTests
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(300);

    [Fact]
    public async Task ExpectFindsOnlyTheSpecsOwnRecords()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders"));
        await using var first = run.CreateScope(channel: null, specName: "first");
        await using var second = run.CreateScope(channel: null, specName: "second");
        KafkaSuite.Feed(first, "orders", """{"total":10}""", $"lamina.test={first.TestId}");
        KafkaSuite.Feed(second, "orders", """{"total":20}""", $"other=x, lamina.test = {second.TestId}");

        var record = await second.Services.GetRequiredService<SutKafka>()
            .ExpectAsync<Order>("orders", _ => true, Short, "the order is emitted");

        record.Value.ShouldBe(new Order(20));
        record.Key.ShouldBe("order-1");
        record.Header("baggage").ShouldBe($"other=x, lamina.test = {second.TestId}");
    }

    [Fact]
    public async Task ExpectReturnsTheFirstRecordThatMatches()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders"));
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        KafkaSuite.Feed(spec, "orders", """{"total":10}""", $"lamina.test={spec.TestId}", ("event-type", "OrderCompleted"));
        KafkaSuite.Feed(spec, "orders", """{"total":30}""", $"lamina.test={spec.TestId}", ("event-type", "OrderCompleted"));

        var record = await spec.Services.GetRequiredService<SutKafka>()
            .ExpectAsync<Order>("orders", r => r.Value.Total > 20 && r.Header("event-type") == "OrderCompleted", Short, "the big order is emitted");

        record.Value.ShouldBe(new Order(30));
    }

    [Fact]
    public async Task ARecordThatIsNotATDoesNotMatch()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders"));
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        KafkaSuite.Feed(spec, "orders", """{"refund":true}""", $"lamina.test={spec.TestId}", ("event-type", "OrderRefunded"));
        KafkaSuite.Feed(spec, "orders", """{"total":10}""", $"lamina.test={spec.TestId}", ("event-type", "OrderCompleted"));

        var record = await spec.Services.GetRequiredService<SutKafka>().ExpectAsync<Order>("orders", _ => true, Short, "the order is emitted");

        record.Header("event-type").ShouldBe("OrderCompleted");
    }

    [Fact]
    public async Task ATimeoutListsTheSpecsRecordsAndWhyEachDidNotMatch()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders"));
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        await using var other = run.CreateScope(channel: null, specName: "other");
        KafkaSuite.Feed(spec, "orders", """{"refund":true}""", $"lamina.test={spec.TestId}", ("event-type", "OrderRefunded"));
        KafkaSuite.Feed(spec, "orders", """{"total":10}""", $"lamina.test={spec.TestId}", ("event-type", "OrderCompleted"));
        KafkaSuite.Feed(other, "orders", """{"total":99}""", $"lamina.test={other.TestId}");

        var error = await Should.ThrowAsync<EventuallyFailedException>(() => spec.Services.GetRequiredService<SutKafka>()
            .ExpectAsync<Order>("orders", r => r.Value.Total == 50, Short, "the order totalling 50 is emitted"));

        error.Message.ShouldStartWith("Gave up waiting: the order totalling 50 is emitted");
        var lines = error.Message.Split(Environment.NewLine);
        lines.ShouldContain($"Records on 'orders' for test ID {spec.TestId}, oldest first:");
        lines.ShouldContain(line => line.Contains("[event-type=OrderRefunded, baggage=lamina.test=", StringComparison.Ordinal)
            && line.Contains("""{"refund":true}: not a Order:""", StringComparison.Ordinal));
        lines.ShouldContain(line => line.EndsWith("""{"total":10}: didn't match""", StringComparison.Ordinal) && line.Contains("key order-1", StringComparison.Ordinal));
        error.Message.ShouldNotContain("99");
        error.Message.ShouldNotContain("no lamina.test baggage");
    }

    [Fact]
    public async Task ATimeoutWithNoRecordsSaysSoAndHintsAtRecordsThatArrivedWithNoTestId()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders", "shipments"));
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        KafkaSuite.Feed(spec, "orders", """{"total":10}""", baggage: null);
        KafkaSuite.Feed(spec, "orders", """{"total":20}""", baggage: "other=x");
        KafkaSuite.Feed(spec, "shipments", """{"total":30}""", baggage: null);

        var error = await Should.ThrowAsync<EventuallyFailedException>(() => spec.Services.GetRequiredService<SutKafka>()
            .ExpectAsync<Order>("orders", _ => true, Short, "the order is emitted"));

        var lines = error.Message.Split(Environment.NewLine);
        lines.ShouldContain($"No records on 'orders' carry test ID {spec.TestId}.");
        lines[^1].ShouldBe("2 records arrived on 'orders' since run start with no lamina.test baggage: correlation may have been lost before produce (Plan.md §6.8, Baggage.Current).");
    }

    [Fact]
    public async Task AFatalProbeErrorIsRethrownFromEveryLaterExpect()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders"));
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        var fatal = new InvalidOperationException("Broker: fenced");
        spec.Services.GetRequiredService<KafkaProbe>().Fail(fatal);
        var kafka = spec.Services.GetRequiredService<SutKafka>();

        var first = Should.Throw<InvalidOperationException>(() => { _ = kafka.ExpectAsync<Order>("orders", _ => true, Short, "the order is emitted"); });
        var second = Should.Throw<InvalidOperationException>(() => { _ = kafka.ExpectAsync<Order>("orders", _ => true, Short, "the order is emitted"); });

        first.Message.ShouldBe("The Kafka probe stopped reading: Broker: fenced");
        first.InnerException.ShouldBeSameAs(fatal);
        second.InnerException.ShouldBeSameAs(fatal);
    }

    [Fact]
    public async Task AFatalProbeErrorDuringTheWaitIsRethrownInsteadOfTheTimeout()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders"));
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        var fatal = new InvalidOperationException("Broker: fenced");

        var expecting = spec.Services.GetRequiredService<SutKafka>().ExpectAsync<Order>("orders", _ => true, Short, "the order is emitted");
        spec.Services.GetRequiredService<KafkaProbe>().Fail(fatal);

        (await Should.ThrowAsync<InvalidOperationException>(() => expecting)).InnerException.ShouldBeSameAs(fatal);
    }

    [Fact]
    public async Task ExpectingOnATopicThatIsNotProbedThrowsAtOnceNamingTheFix()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders"));
        await using var spec = run.CreateScope(channel: null, specName: "spec");

        var kafka = spec.Services.GetRequiredService<SutKafka>();

        var error = Should.Throw<InvalidOperationException>(() => { _ = kafka.ExpectAsync<Order>("shipments", _ => true, TimeSpan.FromMinutes(1), "the shipment is emitted"); });

        error.Message.ShouldBe("""'shipments' isn't a probed topic. Declare it in the suite's Configure, as AddKafka("kafka", k => k.Probe("shipments")). Probed: orders.""");
    }

    [Fact]
    public async Task ACustomDeserialiserReadsTheValue()
    {
        await using var run = await KafkaSuite.StartAsync(k => k.Probe("orders"));
        await using var spec = run.CreateScope(channel: null, specName: "spec");
        KafkaSuite.Feed(spec, "orders", "12", $"lamina.test={spec.TestId}");

        var record = await spec.Services.GetRequiredService<SutKafka>().ExpectAsync(
            "orders", _ => true, Short, "the order is emitted", bytes => new Order(bytes.Length));

        record.Value.ShouldBe(new Order(2));
    }
}

public sealed record Order(decimal Total);
