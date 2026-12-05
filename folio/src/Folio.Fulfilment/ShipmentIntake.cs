using Folio.Events;
using Lamina.Runtime;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Folio.Fulfilment;

// Takes a completed order: records its shipment as Queued, with the current test context, then queues the booking. Delivery is at
// least once, so an order that already has a shipment changes nothing.
internal sealed class ShipmentIntake(FulfilmentDbContext db, BookingQueue queue, TimeProvider time)
{
    internal async Task ReceiveAsync(OrderCompleted order, CancellationToken cancellationToken)
    {
        if (await db.Shipments.AnyAsync(s => s.OrderId == order.OrderId, cancellationToken))
        {
            return;
        }

        var context = LaminaTestContext.Capture();
        var shipment = new Shipment
        {
            Id = Guid.CreateVersion7(),
            OrderId = order.OrderId,
            CustomerEmail = order.CustomerEmail,
            Items = order.Lines.Count,
            Status = ShipmentStatus.Queued,
            TestContext = context.ToBaggage(),
            CreatedAt = time.GetUtcNow(),
        };
        db.Shipments.Add(shipment);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return;
        }

        queue.Enqueue(shipment.Booking, context);
    }
}
