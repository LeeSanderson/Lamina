using System.Globalization;
using Folio.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Folio.Notifications.Tests;

// Notifications' outbox and dispatcher in a host of their own: an in-memory database, a watched fake clock, and a fake email
// gateway whose answers come from the test. Events arrive through the intake, as the ShipmentCollected consumer hands them over.
internal sealed class DispatchHarness : IAsyncDisposable
{
    internal static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    internal static readonly TimeSpan FirstBackOff = TimeSpan.FromMilliseconds(50);
    internal static readonly TimeSpan MaxBackOff = TimeSpan.FromSeconds(1);

    private readonly IHost _host;

    private DispatchHarness(WatchedClock clock, FakeEmailGateway gateway, IHost host)
    {
        Clock = clock;
        Gateway = gateway;
        _host = host;
    }

    internal WatchedClock Clock { get; }

    internal FakeEmailGateway Gateway { get; }

    internal static DispatchHarness GatewayAnswering(Func<int, HttpResponseMessage> answer)
    {
        var clock = new WatchedClock();
        var gateway = new FakeEmailGateway(clock, answer);
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration["Clients:EmailGateway"] = "http://email-gateway";
        builder.Configuration["EmailGateway:Dispatch:PollInterval"] = PollInterval.ToString("c", CultureInfo.InvariantCulture);
        builder.Configuration["EmailGateway:Dispatch:FirstBackOff"] = FirstBackOff.ToString("c", CultureInfo.InvariantCulture);
        builder.Configuration["EmailGateway:Dispatch:MaxBackOff"] = MaxBackOff.ToString("c", CultureInfo.InvariantCulture);
        builder.Services.AddSingleton<TimeProvider>(clock);
        var database = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<NotificationsDbContext>(options => options.UseInMemoryDatabase(database));
        builder.AddEmailDispatch();
        builder.Services.AddHttpClient<EmailGatewayClient>().ConfigurePrimaryHttpMessageHandler(() => gateway);
        return new DispatchHarness(clock, gateway, builder.Build());
    }

    // Starts the host and waits for the dispatcher's first, empty, pass to finish, so the test's events arrive while it sleeps.
    internal async Task StartAsync()
    {
        await _host.StartAsync(TestContext.Current.CancellationToken);
        (await Clock.NextWaitAsync()).ShouldBe(PollInterval);
    }

    // As the ShipmentCollected consumer hands over an event.
    internal async Task<Guid> ShipmentCollectedAsync(string customerEmail, string trackingReference)
    {
        var orderId = Guid.NewGuid();
        await ShipmentCollectedAsync(new ShipmentCollected(orderId, "shp_4k2m", trackingReference, customerEmail));
        return orderId;
    }

    internal async Task ShipmentCollectedAsync(ShipmentCollected collected)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OutboxIntake>().ReceiveAsync(collected, TestContext.Current.CancellationToken);
    }

    internal async Task<IReadOnlyList<OutboxMessage>> OutboxAsync(Guid orderId)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Outbox.AsNoTracking()
            .Where(m => m.OrderId == orderId)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync(CancellationToken.None);
        _host.Dispose();
    }
}
