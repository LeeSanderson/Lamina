namespace Folio.Fulfilment.Acceptance.Dsl;

public interface IShipmentsDriver
{
    // Null while Fulfilment has no shipment for the order.
    Task<TrackedShipment?> ReadShipmentAsync(string orderId);
}
