using Folio.Events;
using Lamina.Runtime;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Folio.Notifications;

// Takes a collected shipment: records its email in the outbox, with the current test context, for the dispatcher to send. Delivery
// is at least once, so an order that already has the email changes nothing.
internal sealed class OutboxIntake(NotificationsDbContext db, TimeProvider time)
{
    internal async Task ReceiveAsync(ShipmentCollected collected, CancellationToken cancellationToken)
    {
        if (await db.Outbox.AnyAsync(m => m.OrderId == collected.OrderId && m.Kind == OutboxMessage.ShipmentCollected, cancellationToken))
        {
            return;
        }

        var now = time.GetUtcNow();
        db.Outbox.Add(new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            OrderId = collected.OrderId,
            Kind = OutboxMessage.ShipmentCollected,
            Recipient = collected.CustomerEmail,
            TrackingReference = collected.TrackingReference,
            TestContext = LaminaTestContext.Capture().ToBaggage(),
            CreatedAt = now,
            NextAttemptAt = now,
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
        }
    }
}
