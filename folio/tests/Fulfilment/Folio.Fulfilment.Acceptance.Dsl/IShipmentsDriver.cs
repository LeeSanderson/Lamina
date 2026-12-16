namespace Folio.Fulfilment.Acceptance.Dsl;

public interface IShipmentsDriver
{
    Task<TrackedShipment?> ReadShipmentAsync(string orderId);
}
