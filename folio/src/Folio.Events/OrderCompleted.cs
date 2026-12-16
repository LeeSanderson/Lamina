namespace Folio.Events;

public sealed record OrderCompleted(
    Guid OrderId,
    Guid CustomerId,
    string CustomerEmail,
    IReadOnlyList<OrderLine> Lines,
    decimal Total,
    string Currency);

public sealed record OrderLine(Guid BookId, int Quantity, decimal UnitPrice);
