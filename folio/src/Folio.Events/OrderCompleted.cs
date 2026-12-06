namespace Folio.Events;

// Published at least once, so consumers deduplicate by order ID. Total is at the placement price.
public sealed record OrderCompleted(
    Guid OrderId,
    Guid CustomerId,
    string CustomerEmail,
    IReadOnlyList<OrderLine> Lines,
    decimal Total,
    string Currency);

public sealed record OrderLine(Guid BookId, int Quantity, decimal UnitPrice);
