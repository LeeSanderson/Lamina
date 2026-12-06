namespace Folio.Events;

// Published for every collected webhook the carrier sends, so at least once: consumers deduplicate by order ID.
public sealed record ShipmentCollected(
    Guid OrderId,
    string ShipmentId,
    string TrackingReference,
    string CustomerEmail);
