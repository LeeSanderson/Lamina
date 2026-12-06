using System.Net;
using System.Text;

namespace Folio.Fulfilment.Tests;

public sealed class BookingWorkerTests
{
    private const string Booked = """{ "shipmentId": "shp_4k2m", "trackingReference": "TRK-88213" }""";

    [Fact]
    public async Task BookingIsRetriedWhileTheCarrierIsDownBackingOffFrom50MsDoublingUpTo1SAndNeverGivingUp()
    {
        await using var harness = BookingHarness.CarrierAnswering(call => call switch
        {
            1 => Answer(HttpStatusCode.ServiceUnavailable),
            2 => Answer(HttpStatusCode.InternalServerError),
            3 => throw new HttpRequestException("Connection refused (carrier:80)"),
            4 => throw new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout of 5 seconds elapsing."),
            < 8 => Answer(HttpStatusCode.ServiceUnavailable),
            _ => Answer(HttpStatusCode.Created, Booked),
        });
        await harness.StartAsync();
        var orderedAt = harness.Clock.GetUtcNow();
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

        var orderId = await harness.OrderCompletedAsync("alice@folio.test", items: 2);
        foreach (var backOff in backOffs)
        {
            await harness.Carrier.NextCallAsync();
            (await harness.Clock.NextWaitAsync()).ShouldBe(backOff);
            harness.Clock.Advance(backOff);
        }

        await harness.Carrier.NextCallAsync();
        var shipment = await harness.ReadOnceNoLongerQueuedAsync(orderId);

        shipment.Status.ShouldBe(ShipmentStatus.Booked);
        shipment.TrackingReference.ShouldBe("TRK-88213");
        harness.Carrier.Calls.Select(c => c.At).ShouldBe(
        [
            orderedAt,
            orderedAt + TimeSpan.FromMilliseconds(50),
            orderedAt + TimeSpan.FromMilliseconds(150),
            orderedAt + TimeSpan.FromMilliseconds(350),
            orderedAt + TimeSpan.FromMilliseconds(750),
            orderedAt + TimeSpan.FromMilliseconds(1550),
            orderedAt + TimeSpan.FromMilliseconds(2550),
            orderedAt + TimeSpan.FromMilliseconds(3550),
        ]);
        harness.Carrier.Calls.ShouldAllBe(c => c.Method == HttpMethod.Post && c.Path == "/shipments" && c.Reference == orderId.ToString());
        var body = harness.Carrier.Calls[0].Body!;
        body["recipient"]!["email"]!.GetValue<string>().ShouldBe("alice@folio.test");
        body["items"]!.GetValue<int>().ShouldBe(2);
    }

    [Fact]
    public async Task ABookingTheCarrierRefusesWithA4xxFailsWithoutARetry()
    {
        await using var harness = BookingHarness.CarrierAnswering(_ => Answer(HttpStatusCode.UnprocessableEntity, """{ "error": "invalid_recipient" }"""));
        await harness.StartAsync();

        var orderId = await harness.OrderCompletedAsync("alice@folio.test", items: 1);
        await harness.Carrier.NextCallAsync();
        var shipment = await harness.ReadOnceNoLongerQueuedAsync(orderId);

        shipment.Status.ShouldBe(ShipmentStatus.BookingFailed);
        shipment.TrackingReference.ShouldBeNull();
        harness.Clock.Advance(TimeSpan.FromMinutes(5));
        harness.Carrier.Calls.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task EveryBookingAttemptCarriesTheOrderIdAsItsIdempotencyKeySoTheCarrierBooksOnce()
    {
        await using var harness = BookingHarness.CarrierAnswering(call =>
            Answer(HttpStatusCode.Created, call == 1 ? "<html>Booked</html>" : Booked));
        await harness.StartAsync();

        var orderId = await harness.OrderCompletedAsync("alice@folio.test", items: 1);
        await harness.Carrier.NextCallAsync();
        harness.Clock.Advance(await harness.Clock.NextWaitAsync());
        await harness.Carrier.NextCallAsync();
        var shipment = await harness.ReadOnceNoLongerQueuedAsync(orderId);

        shipment.Status.ShouldBe(ShipmentStatus.Booked);
        harness.Carrier.Calls.Select(c => c.IdempotencyKey).ShouldBe([orderId.ToString(), orderId.ToString()]);
    }

    [Fact]
    public async Task ABookingFulfilmentCouldNotRecordIsTriedAgainAfterABackOffAndRecorded()
    {
        await using var harness = BookingHarness.CarrierAnswering(_ => Answer(HttpStatusCode.Created, Booked), failedRecordings: 1);
        await harness.StartAsync();

        var orderId = await harness.OrderCompletedAsync("alice@folio.test", items: 1);
        await harness.Carrier.NextCallAsync();
        (await harness.Clock.NextWaitAsync()).ShouldBe(BookingHarness.FirstBackOff);
        harness.Clock.Advance(BookingHarness.FirstBackOff);
        await harness.Carrier.NextCallAsync();
        var shipment = await harness.ReadOnceNoLongerQueuedAsync(orderId);

        shipment.Status.ShouldBe(ShipmentStatus.Booked);
        shipment.TrackingReference.ShouldBe("TRK-88213");
        harness.Carrier.Calls.Select(c => c.IdempotencyKey).ShouldBe([orderId.ToString(), orderId.ToString()]);
    }

    [Fact]
    public async Task AtStartUpQueuedShipmentsAreBookedAgainAndOthersAreLeftAlone()
    {
        await using var harness = BookingHarness.CarrierAnswering(_ => Answer(HttpStatusCode.Created, Booked));
        var booked = await harness.AStoredShipmentAsync(ShipmentStatus.Booked, "lamina.test=spec-1");
        var failed = await harness.AStoredShipmentAsync(ShipmentStatus.BookingFailed, "lamina.test=spec-2");
        var queued = await harness.AStoredShipmentAsync(ShipmentStatus.Queued, "lamina.test=spec-3");

        await harness.StartAsync();
        var call = await harness.Carrier.NextCallAsync();
        var shipment = await harness.ReadOnceNoLongerQueuedAsync(queued);

        call.Reference.ShouldBe(queued.ToString());
        shipment.Status.ShouldBe(ShipmentStatus.Booked);
        harness.Carrier.Calls.ShouldHaveSingleItem();
        (await harness.ReadAsync(booked)).Status.ShouldBe(ShipmentStatus.Booked);
        (await harness.ReadAsync(failed)).Status.ShouldBe(ShipmentStatus.BookingFailed);
    }

    private static HttpResponseMessage Answer(HttpStatusCode status) => new(status);

    private static HttpResponseMessage Answer(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
}
