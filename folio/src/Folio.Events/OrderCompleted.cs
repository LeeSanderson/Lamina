namespace Folio.Events;

// Commerce completed an order: its payment is confirmed. Published on folio.commerce.orders, keyed by order ID, at least once,
// so consumers deduplicate by order ID. Total is at the placement price; currency is always GBP.
public sealed record OrderCompleted(
    Guid OrderId,
    Guid CustomerId,
    string CustomerEmail,
    IReadOnlyList<OrderLine> Lines,
    decimal Total,
    string Currency);

public sealed record OrderLine(Guid BookId, int Quantity, decimal UnitPrice);
