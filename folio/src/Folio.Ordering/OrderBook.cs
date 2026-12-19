using Microsoft.EntityFrameworkCore;

namespace Folio.Ordering;

internal sealed class OrderBook(
    OrderingDbContext db,
    CustomersClient customers,
    CatalogueClient catalogue,
    PaymentsClient payments,
    OrderEventPublisher events,
    TimeProvider time)
{
    internal async Task<Placement> PlaceAsync(Guid orderId, string subject, string? customerEmail, Guid bookId, int quantity, string cardToken, CancellationToken cancellationToken)
    {
        var book = await catalogue.GetBookAsync(bookId, cancellationToken);
        if (book is null)
        {
            return Placement.NoSuchBook;
        }

        var customerId = await customers.EnsureCustomerAsync(subject, cancellationToken);
        var existing = await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (existing is not null)
        {
            var keyIsAnotherCustomers = existing.CustomerId != customerId;
            return keyIsAnotherCustomers ? Placement.KeyAlreadyUsed : Placement.Placed(await PayIfPendingAsync(existing, cardToken, cancellationToken));
        }

        var reservation = await catalogue.ReserveAsync(orderId, bookId, quantity, cancellationToken);
        if (reservation != ReservationResult.StockHeld)
        {
            return reservation == ReservationResult.NotEnoughStock ? Placement.NotEnoughStock : Placement.NoSuchBook;
        }

        var order = new Order
        {
            Id = orderId,
            CustomerId = customerId,
            CustomerEmail = customerEmail,
            BookId = bookId,
            Quantity = quantity,
            Amount = book.Price * quantity,
            Status = OrderStatus.Pending,
            PlacedAt = time.GetUtcNow(),
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        return Placement.Placed(await PayIfPendingAsync(order, cardToken, cancellationToken));
    }

    private async Task<Order> PayIfPendingAsync(Order order, string cardToken, CancellationToken cancellationToken)
    {
        if (order.Status != OrderStatus.Pending)
        {
            return order;
        }

        var payment = await payments.CreatePaymentAsync(order.Id, order.Amount, cardToken, cancellationToken);
        if (payment is not (PaymentAnswer.Declined or PaymentAnswer.Failed))
        {
            return order;
        }

        var outcome = payment == PaymentAnswer.Declined ? PaymentOutcome.Declined : PaymentOutcome.Failed;
        return await ApplyOutcomeAsync(order, outcome, cancellationToken);
    }

    internal async Task<Order?> FindForSubjectAsync(Guid id, string subject, CancellationToken cancellationToken)
    {
        var customerId = await customers.EnsureCustomerAsync(subject, cancellationToken);
        return await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id && o.CustomerId == customerId, cancellationToken);
    }

    internal async Task<Order?> RecordPaymentOutcomeAsync(Guid id, PaymentOutcome outcome, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id, cancellationToken);
        return order is null ? null : await ApplyOutcomeAsync(order, outcome, cancellationToken);
    }

    private async Task<Order> ApplyOutcomeAsync(Order order, PaymentOutcome outcome, CancellationToken cancellationToken)
    {
        var settled = order.Status == OrderStatus.Pending ? await SettleAsync(order, outcome, cancellationToken) : order;

        if (settled.Status == OrderStatus.Confirmed && outcome == PaymentOutcome.Confirmed)
        {
            await events.PublishCompletedAsync(settled, cancellationToken);
        }

        return settled;
    }

    private async Task<Order> SettleAsync(Order order, PaymentOutcome outcome, CancellationToken cancellationToken)
    {
        var (status, reason) = outcome switch
        {
            PaymentOutcome.Confirmed => (OrderStatus.Confirmed, default(RejectionReason?)),
            PaymentOutcome.Declined => (OrderStatus.Rejected, RejectionReason.PaymentDeclined),
            PaymentOutcome.Failed => (OrderStatus.Rejected, RejectionReason.PaymentFailed),
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unknown payment outcome."),
        };

        if (status == OrderStatus.Confirmed)
        {
            await catalogue.CommitAsync(order.Id, cancellationToken);
        }
        else
        {
            await catalogue.ReleaseAsync(order.Id, cancellationToken);
        }

        await db.Orders
            .Where(o => o.Id == order.Id && o.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, status).SetProperty(o => o.RejectionReason, reason), cancellationToken);
        return await db.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id, cancellationToken);
    }
}

internal sealed record Placement(Order? Order, PlacementFailure? Failure)
{
    internal static Placement NoSuchBook { get; } = new(Order: null, PlacementFailure.NoSuchBook);

    internal static Placement NotEnoughStock { get; } = new(Order: null, PlacementFailure.NotEnoughStock);

    internal static Placement KeyAlreadyUsed { get; } = new(Order: null, PlacementFailure.KeyAlreadyUsed);

    internal static Placement Placed(Order order) => new(order, Failure: null);
}

internal enum PlacementFailure
{
    NoSuchBook,
    NotEnoughStock,
    KeyAlreadyUsed,
}
