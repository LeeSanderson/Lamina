namespace Folio.Events;

public sealed record ShipmentCollected(
    Guid OrderId,
    string ShipmentId,
    string TrackingReference,
    string CustomerEmail);
