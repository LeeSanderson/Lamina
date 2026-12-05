namespace Folio.Events;

// The carrier collected an order's shipment. Published on folio.fulfilment.shipments, keyed by order ID, on every collected
// webhook the carrier sends, so delivery is at least once and consumers deduplicate by order ID. Occurred-at is the carrier's
// collection time.
public sealed record ShipmentCollected(
    Guid OrderId,
    string ShipmentId,
    string TrackingReference,
    string CustomerEmail);
