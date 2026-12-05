using System.Net;
using Folio.Events;

namespace Folio.Notifications.Tests;

public sealed class EmailDispatcherTests
{
    [Fact]
    public async Task ACollectedShipmentIsEmailedToTheCustomerAtTheNextPollAndMarkedSent()
    {
        await using var harness = DispatchHarness.GatewayAnswering(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        await harness.StartAsync();

        var orderId = await harness.ShipmentCollectedAsync("alice@folio.test", "TRK-88213");
        harness.Clock.Advance(DispatchHarness.PollInterval);
        var call = await harness.Gateway.NextCallAsync();
        var sentAt = harness.Clock.GetUtcNow();
        (await harness.Clock.NextWaitAsync()).ShouldBe(DispatchHarness.PollInterval);

        call.Method.ShouldBe(HttpMethod.Post);
        call.Path.ShouldBe("/messages");
        call.To.ShouldBe("alice@folio.test");
        call.Body!["template"]!.GetValue<string>().ShouldBe("shipment-collected");
        call.Body["data"]!["orderId"]!.GetValue<string>().ShouldBe(orderId.ToString());
        call.Body["data"]!["trackingReference"]!.GetValue<string>().ShouldBe("TRK-88213");
        var message = (await harness.OutboxAsync(orderId)).ShouldHaveSingleItem();
        message.SentAt.ShouldBe(sentAt);
    }

    [Fact]
    public async Task ASentMessageIsNeverSentAgain()
    {
        await using var harness = DispatchHarness.GatewayAnswering(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        await harness.StartAsync();

        await harness.ShipmentCollectedAsync("alice@folio.test", "TRK-88213");
        harness.Clock.Advance(DispatchHarness.PollInterval);
        await harness.Gateway.NextCallAsync();
        (await harness.Clock.NextWaitAsync()).ShouldBe(DispatchHarness.PollInterval);
        harness.Clock.Advance(DispatchHarness.PollInterval);
        (await harness.Clock.NextWaitAsync()).ShouldBe(DispatchHarness.PollInterval);

        harness.Gateway.Calls.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ARepeatedShipmentCollectedEventSendsOneEmail()
    {
        await using var harness = DispatchHarness.GatewayAnswering(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        await harness.StartAsync();
        var collected = new ShipmentCollected(Guid.NewGuid(), "shp_4k2m", "TRK-88213", "alice@folio.test");

        await harness.ShipmentCollectedAsync(collected);
        await harness.ShipmentCollectedAsync(collected);
        harness.Clock.Advance(DispatchHarness.PollInterval);
        await harness.Gateway.NextCallAsync();
        (await harness.Clock.NextWaitAsync()).ShouldBe(DispatchHarness.PollInterval);

        harness.Gateway.Calls.ShouldHaveSingleItem();
        (await harness.OutboxAsync(collected.OrderId)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task AFailedSendIsRetriedBackingOffFrom50MsDoublingUpTo1SAndNeverGivingUp()
    {
        await using var harness = DispatchHarness.GatewayAnswering(call => call switch
        {
            1 => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            2 => new HttpResponseMessage(HttpStatusCode.InternalServerError),
            3 => throw new HttpRequestException("Connection refused (email-gateway:80)"),
            4 => throw new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout of 5 seconds elapsing."),
            < 8 => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            _ => new HttpResponseMessage(HttpStatusCode.Accepted),
        });
        await harness.StartAsync();
        TimeSpan[] backOffs =
        [
            TimeSpan.FromMilliseconds(50),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(200),
            TimeSpan.FromMilliseconds(400),
            TimeSpan.FromMilliseconds(800),
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(1),
        ];

        var orderId = await harness.ShipmentCollectedAsync("alice@folio.test", "TRK-88213");
        harness.Clock.Advance(DispatchHarness.PollInterval);
        var firstSendAt = harness.Clock.GetUtcNow();
        foreach (var backOff in backOffs)
        {
            await harness.Gateway.NextCallAsync();
            (await harness.Clock.NextWaitAsync()).ShouldBe(backOff);
            (await harness.OutboxAsync(orderId)).ShouldHaveSingleItem().SentAt.ShouldBeNull();
            harness.Clock.Advance(backOff);
        }

        await harness.Gateway.NextCallAsync();
        (await harness.Clock.NextWaitAsync()).ShouldBe(DispatchHarness.PollInterval);

        harness.Gateway.Calls.Select(c => c.At).ShouldBe(
        [
            firstSendAt,
            firstSendAt + TimeSpan.FromMilliseconds(50),
            firstSendAt + TimeSpan.FromMilliseconds(150),
            firstSendAt + TimeSpan.FromMilliseconds(350),
            firstSendAt + TimeSpan.FromMilliseconds(750),
            firstSendAt + TimeSpan.FromMilliseconds(1550),
            firstSendAt + TimeSpan.FromMilliseconds(2550),
            firstSendAt + TimeSpan.FromMilliseconds(3550),
        ]);
        harness.Gateway.Calls.ShouldAllBe(c => c.To == "alice@folio.test");
        (await harness.OutboxAsync(orderId)).ShouldHaveSingleItem().SentAt.ShouldBe(firstSendAt + TimeSpan.FromMilliseconds(3550));
    }
}
