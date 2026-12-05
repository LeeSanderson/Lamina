using System.Net;
using Folio.Fulfilment.Acceptance.Dsl;
using Lamina.Drivers.Http;

namespace Folio.Fulfilment.Acceptance.Drivers;

internal sealed class ApiShipmentsDriver(SutHttpClients clients) : IShipmentsDriver
{
    public async Task<TrackedShipment?> ReadShipmentAsync(string orderId)
    {
        using var response = await clients.For(ApiDrivers.Fulfilment).GetAsync(new Uri($"shipments/{orderId}", UriKind.Relative));
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        var shipment = await response.ReadJsonAsync<ShipmentView>(CancellationToken.None);
        return new TrackedShipment(shipment.Status, shipment.TrackingReference);
    }

    private sealed record ShipmentView(string Status, string? TrackingReference);
}
