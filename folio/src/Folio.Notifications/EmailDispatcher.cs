using Lamina.Runtime;
using Microsoft.EntityFrameworkCore;

namespace Folio.Notifications;

// Sends the outbox's due messages, each in the test context it was queued in, and marks each sent once the gateway takes it. A
// message the gateway doesn't take is tried again after a back-off, and never given up. Between passes it sleeps until the next
// retry falls due or the poll interval passes, whichever is sooner.
internal sealed partial class EmailDispatcher(
    IServiceScopeFactory scopes,
    DispatchPolicy policy,
    TimeProvider time,
    ILogger<EmailDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                TimeSpan wait;
                try
                {
                    wait = await DispatchDueAsync(stoppingToken);
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    LogPassFailed(exception);
                    wait = policy.FirstBackOff;
                }

                await Task.Delay(wait, time, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Stopping; unsent messages are sent after the next start.
        }
    }

    // Returns how long to sleep before the next pass.
    private async Task<TimeSpan> DispatchDueAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var gateway = scope.ServiceProvider.GetRequiredService<EmailGatewayClient>();

        var now = time.GetUtcNow();
        var due = await db.Outbox
            .Where(m => m.SentAt == null && m.NextAttemptAt <= now)
            .OrderBy(m => m.NextAttemptAt)
            .ToListAsync(cancellationToken);
        foreach (var message in due)
        {
            await SendAsync(message, gateway, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        var next = await db.Outbox
            .Where(m => m.SentAt == null)
            .OrderBy(m => m.NextAttemptAt)
            .Select(m => new { m.NextAttemptAt })
            .FirstOrDefaultAsync(cancellationToken);
        var untilNext = next is null ? policy.PollInterval : next.NextAttemptAt - time.GetUtcNow();
        return untilNext < TimeSpan.Zero ? TimeSpan.Zero : Min(untilNext, policy.PollInterval);
    }

    private async Task SendAsync(OutboxMessage message, EmailGatewayClient gateway, CancellationToken cancellationToken)
    {
        bool sent;
        using (TestContextSnapshot.FromBaggage(message.TestContext).Restore())
        {
            sent = await gateway.SendAsync(
                new EmailMessage(message.Recipient, message.Kind, new ShipmentCollectedData(message.OrderId, message.TrackingReference)),
                cancellationToken);
        }

        var now = time.GetUtcNow();
        if (sent)
        {
            message.SentAt = now;
            return;
        }

        message.Attempts++;
        var wait = policy.BackOffAfter(message.Attempts);
        message.NextAttemptAt = now + wait;
        LogGatewayUnavailable(message.Kind, message.OrderId, message.Attempts, wait);
    }

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;

    [LoggerMessage(Level = LogLevel.Error, Message = "An email dispatch pass failed; trying again after the first back-off.")]
    private partial void LogPassFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The email gateway didn't take the {Kind} email for order {OrderId} (attempt {Attempt}); trying again in {Wait}.")]
    private partial void LogGatewayUnavailable(string kind, Guid orderId, int attempt, TimeSpan wait);
}

internal sealed record DispatchPolicy(TimeSpan PollInterval, TimeSpan FirstBackOff, TimeSpan MaxBackOff)
{
    private const double Growth = 2;

    internal TimeSpan BackOffAfter(int attempts)
    {
        var grown = FirstBackOff.TotalMilliseconds * Math.Pow(Growth, attempts - 1);
        return grown >= MaxBackOff.TotalMilliseconds ? MaxBackOff : TimeSpan.FromMilliseconds(grown);
    }
}

internal static class EmailDispatchRegistration
{
    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan DefaultFirstBackOff = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan DefaultMaxBackOff = TimeSpan.FromMinutes(1);

    // Registers the outbox and everything that sends it, but not the ShipmentCollected consumer that feeds it.
    internal static void AddEmailDispatch(this IHostApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection("EmailGateway:Dispatch");
        builder.Services.AddSingleton(new DispatchPolicy(
            section.GetValue<TimeSpan?>("PollInterval") ?? DefaultPollInterval,
            section.GetValue<TimeSpan?>("FirstBackOff") ?? DefaultFirstBackOff,
            section.GetValue<TimeSpan?>("MaxBackOff") ?? DefaultMaxBackOff));
        builder.Services.AddScoped<OutboxIntake>();
        builder.AddEmailGatewayClient();
        builder.Services.AddHostedService<EmailDispatcher>();
    }
}
