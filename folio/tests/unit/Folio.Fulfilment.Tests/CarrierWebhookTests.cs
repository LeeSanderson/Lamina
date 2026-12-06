using System.Net;
using System.Net.Http.Json;
using Confluent.Kafka;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Folio.Fulfilment.Tests;

public sealed class CarrierWebhookTests : IAsyncDisposable
{
    private const string CarrierShipmentId = "shp_4k2m";

    private readonly string _database = Guid.NewGuid().ToString();
    private readonly IProducer<string, byte[]> _kafka = Substitute.For<IProducer<string, byte[]>>();
    private WebApplication? _app;

    [Fact]
    public async Task ACollectionOfABookedShipmentIsRecordedAndEmitsShipmentCollected()
    {
        var orderId = await AStoredShipmentAsync(ShipmentStatus.Booked);

        var response = await PostAsync(new { type = "shipment.collected", shipmentId = CarrierShipmentId, occurredAt = "2026-12-05T10:00:00Z" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync(orderId)).Status.ShouldBe(ShipmentStatus.Collected);
        await _kafka.Received(1).ProduceAsync("folio.fulfilment.shipments", Arg.Is<Message<string, byte[]>>(m => m.Key == orderId.ToString()), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnotherTypeOfWebhookIsAnswered200AndIgnored()
    {
        var orderId = await AStoredShipmentAsync(ShipmentStatus.Booked);

        var response = await PostAsync(new { type = "shipment.delivered", shipmentId = CarrierShipmentId, occurredAt = "2026-12-05T10:00:00Z" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync(orderId)).Status.ShouldBe(ShipmentStatus.Booked);
        _kafka.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ACollectionOfAnUnknownShipmentIsAnswered404()
    {
        await AStoredShipmentAsync(ShipmentStatus.Booked);

        var response = await PostAsync(new { type = "shipment.collected", shipmentId = "shp_unknown", occurredAt = "2026-12-05T10:00:00Z" });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        _kafka.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ACollectionOfAShipmentNotYetBookedIsAnswered409()
    {
        var orderId = await AStoredShipmentAsync(ShipmentStatus.Queued);

        var response = await PostAsync(new { type = "shipment.collected", shipmentId = CarrierShipmentId, occurredAt = "2026-12-05T10:00:00Z" });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadAsync(orderId)).Status.ShouldBe(ShipmentStatus.Queued);
        _kafka.ReceivedCalls().ShouldBeEmpty();
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }

        _kafka.Dispose();
    }

    private async Task<HttpResponseMessage> PostAsync(object webhook)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<FulfilmentDbContext>(options => options.UseInMemoryDatabase(_database));
        builder.Services.AddSingleton(_kafka);
        builder.Services.AddSingleton<ShipmentEventPublisher>();
        _app = builder.Build();
        _app.MapCarrierWebhookEndpoints();
        await _app.StartAsync(TestContext.Current.CancellationToken);
        using var client = _app.GetTestClient();
        return await client.PostAsJsonAsync(new Uri("/webhooks/carrier", UriKind.Relative), webhook, TestContext.Current.CancellationToken);
    }

    // A shipment the carrier has an ID for, whatever its status: a Queued one is booked but not yet recorded as Booked.
    private async Task<Guid> AStoredShipmentAsync(ShipmentStatus status)
    {
        var shipment = new Shipment
        {
            Id = Guid.CreateVersion7(),
            OrderId = Guid.NewGuid(),
            CustomerEmail = "alice@folio.test",
            Items = 1,
            Status = status,
            CarrierShipmentId = CarrierShipmentId,
            TrackingReference = "TRK-88213",
            TestContext = "lamina.test=spec-1",
            CreatedAt = DateTimeOffset.UnixEpoch,
        };
        await using var db = Db();
        db.Shipments.Add(shipment);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return shipment.OrderId;
    }

    private async Task<Shipment> ReadAsync(Guid orderId)
    {
        await using var db = Db();
        return await db.Shipments.AsNoTracking().SingleAsync(s => s.OrderId == orderId, TestContext.Current.CancellationToken);
    }

    private FulfilmentDbContext Db() =>
        new(new DbContextOptionsBuilder<FulfilmentDbContext>().UseInMemoryDatabase(_database).Options);
}
