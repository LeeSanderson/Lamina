using System.Collections.Concurrent;
using Lamina.Runtime;
using Microsoft.EntityFrameworkCore;

namespace Folio.Fulfilment;

// While the carrier is down, or the answer can't be recorded, a booking is tried again after a back-off and never given up;
// only a 4xx fails it. Bookings run side by side, so one order's trouble never holds up another.
internal sealed partial class BookingWorker(
    BookingQueue queue,
    IServiceScopeFactory scopes,
    BookingBackOff backOff,
    TimeProvider time,
    ILogger<BookingWorker> logger) : BackgroundService
{
    private readonly ConcurrentDictionary<Task, byte> _inFlight = new();

    // Before the OrderCompleted consumer starts, so a shipment is never queued twice: once from its row and once from its event.
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await RequeueQueuedAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    // A shipment whose booking is cut short by stopping stays Queued, and is booked again at the next start.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var queued in queue.ReadAllAsync(stoppingToken))
            {
                var booking = Task.Run(() => BookAsync(queued, stoppingToken), CancellationToken.None);
                _inFlight.TryAdd(booking, 0);
                _ = booking.ContinueWith(
                    done => _inFlight.TryRemove(done, out _),
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }
        }
        finally
        {
            await Task.WhenAll(_inFlight.Keys).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private async Task RequeueQueuedAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var queued = await scope.ServiceProvider.GetRequiredService<FulfilmentDbContext>().Shipments.AsNoTracking()
            .Where(s => s.Status == ShipmentStatus.Queued)
            .OrderBy(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
        foreach (var shipment in queued)
        {
            queue.Enqueue(shipment.Booking, TestContextSnapshot.FromBaggage(shipment.TestContext));
        }

        if (queued.Count > 0)
        {
            LogRequeued(queued.Count);
        }
    }

    private async Task BookAsync(QueuedBooking queued, CancellationToken stoppingToken)
    {
        using var context = queued.Context.Restore();
        var attempt = 0;
        while (!await TryBookAsync(queued.Booking, stoppingToken))
        {
            attempt++;
            var wait = backOff.After(attempt);
            LogTryingAgain(queued.Booking.OrderId, attempt, wait);
            await Task.Delay(wait, time, stoppingToken);
        }
    }

    private async Task<bool> TryBookAsync(Booking booking, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var reply = await scope.ServiceProvider.GetRequiredService<CarrierClient>().BookAsync(booking, stoppingToken);
            if (reply.Answer == CarrierAnswer.Unavailable)
            {
                return false;
            }

            var db = scope.ServiceProvider.GetRequiredService<FulfilmentDbContext>();
            var shipment = await db.Shipments.SingleAsync(s => s.OrderId == booking.OrderId, stoppingToken);
            shipment.Record(reply);
            await db.SaveChangesAsync(stoppingToken);
            return true;
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            LogAttemptFailed(exception, booking.OrderId);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Queued {Count} shipments for booking again at start-up.")]
    private partial void LogRequeued(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Booking the shipment for order {OrderId} failed.")]
    private partial void LogAttemptFailed(Exception exception, Guid orderId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The shipment for order {OrderId} isn't booked yet (attempt {Attempt}); trying again in {Wait}.")]
    private partial void LogTryingAgain(Guid orderId, int attempt, TimeSpan wait);
}

internal sealed record BookingBackOff(TimeSpan FirstBackOff, TimeSpan MaxBackOff)
{
    private const double Growth = 2;

    internal TimeSpan After(int attempts)
    {
        var grown = FirstBackOff.TotalMilliseconds * Math.Pow(Growth, attempts - 1);
        return grown >= MaxBackOff.TotalMilliseconds ? MaxBackOff : TimeSpan.FromMilliseconds(grown);
    }
}

internal static class ShipmentBookingRegistration
{
    private static readonly TimeSpan DefaultFirstBackOff = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan DefaultMaxBackOff = TimeSpan.FromMinutes(1);

    // Registers everything that books shipments, but not the OrderCompleted consumer that feeds it.
    internal static void AddShipmentBooking(this IHostApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection("Carrier:Booking");
        builder.Services.AddSingleton(new BookingBackOff(
            section.GetValue<TimeSpan?>("FirstBackOff") ?? DefaultFirstBackOff,
            section.GetValue<TimeSpan?>("MaxBackOff") ?? DefaultMaxBackOff));
        builder.Services.AddSingleton<BookingQueue>();
        builder.Services.AddScoped<ShipmentIntake>();
        builder.AddCarrierClient();
        builder.Services.AddHostedService<BookingWorker>();
    }
}
