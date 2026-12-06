using System.Diagnostics;
using System.Globalization;
using Folio.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Folio.Fulfilment.Tests;

// Fulfilment's booking in a host of its own: an in-memory database, a watched fake clock, and a fake carrier whose answers
// come from the test. Orders arrive through the intake, as the OrderCompleted consumer hands them over.
internal sealed class BookingHarness : IAsyncDisposable
{
    internal static readonly TimeSpan FirstBackOff = TimeSpan.FromMilliseconds(50);
    internal static readonly TimeSpan MaxBackOff = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly IHost _host;

    private BookingHarness(WatchedClock clock, FakeCarrier carrier, IHost host)
    {
        Clock = clock;
        Carrier = carrier;
        _host = host;
    }

    internal WatchedClock Clock { get; }

    internal FakeCarrier Carrier { get; }

    internal static BookingHarness CarrierAnswering(Func<int, HttpResponseMessage> answer, int failedRecordings = 0)
    {
        var clock = new WatchedClock();
        var carrier = new FakeCarrier(clock, answer);
        var failingRecordings = new FailingRecordings(failedRecordings);
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration["Clients:Carrier"] = "http://carrier";
        builder.Configuration["Carrier:Booking:FirstBackOff"] = FirstBackOff.ToString("c", CultureInfo.InvariantCulture);
        builder.Configuration["Carrier:Booking:MaxBackOff"] = MaxBackOff.ToString("c", CultureInfo.InvariantCulture);
        builder.Services.AddSingleton<TimeProvider>(clock);
        var database = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<FulfilmentDbContext>(options => options.UseInMemoryDatabase(database).AddInterceptors(failingRecordings));
        builder.AddShipmentBooking();
        builder.Services.AddHttpClient<CarrierClient>().ConfigurePrimaryHttpMessageHandler(() => carrier);
        return new BookingHarness(clock, carrier, builder.Build());
    }

    internal Task StartAsync() => _host.StartAsync(TestContext.Current.CancellationToken);

    // As the OrderCompleted consumer hands over an order: one line per item.
    internal async Task<Guid> OrderCompletedAsync(string customerEmail, int items)
    {
        var orderId = Guid.NewGuid();
        var lines = Enumerable.Range(0, items).Select(_ => new OrderLine(Guid.NewGuid(), 1, 7.50m)).ToList();
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ShipmentIntake>().ReceiveAsync(
            new OrderCompleted(orderId, Guid.NewGuid(), customerEmail, lines, 7.50m * items, "GBP"),
            TestContext.Current.CancellationToken);
        return orderId;
    }

    // A shipment left in the database by an earlier run of Fulfilment.
    internal async Task<Guid> AStoredShipmentAsync(ShipmentStatus status, string testContext)
    {
        var shipment = new Shipment
        {
            Id = Guid.CreateVersion7(),
            OrderId = Guid.NewGuid(),
            CustomerEmail = "alice@folio.test",
            Items = 1,
            Status = status,
            TestContext = testContext,
            CreatedAt = Clock.GetUtcNow(),
        };
        await using var scope = _host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FulfilmentDbContext>();
        db.Shipments.Add(shipment);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return shipment.OrderId;
    }

    internal async Task<Shipment> ReadAsync(Guid orderId)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<FulfilmentDbContext>().Shipments.AsNoTracking()
            .SingleAsync(s => s.OrderId == orderId, TestContext.Current.CancellationToken);
    }

    // The worker records the carrier's answer just after the call returns, on its own thread.
    internal async Task<Shipment> ReadOnceNoLongerQueuedAsync(Guid orderId)
    {
        var waited = Stopwatch.StartNew();
        var shipment = await ReadAsync(orderId);
        while (shipment.Status == ShipmentStatus.Queued && waited.Elapsed < Patience)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
            shipment = await ReadAsync(orderId);
        }

        return shipment;
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync(CancellationToken.None);
        _host.Dispose();
    }
}
