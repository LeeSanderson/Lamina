using System.Diagnostics.CodeAnalysis;
using Lamina.Dsl;
using Shouldly;

namespace Folio.Fulfilment.Acceptance.Dsl;

[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "DSL methods read as domain language in specs.")]
public sealed class ShipmentsDsl(IShipmentsDriver driver) : LaminaDsl
{
    private const string Booked = "Booked";

    public async Task ConfirmBooked(string customer)
    {
        var orderId = Recall(FulfilmentKeys.Order(customer));
        var shipment = await Eventually.Until(
            () => driver.ReadShipmentAsync(orderId),
            shipment =>
            {
                shipment.ShouldNotBeNull("Fulfilment should have a shipment for the order");
                shipment.Status.ShouldBe(Booked);
                shipment.TrackingReference.ShouldNotBeNullOrEmpty();
            },
            TimeSpan.FromSeconds(10),
            $"{customer}'s shipment should be {Booked} with a tracking reference");
        Remember(FulfilmentKeys.TrackingReference(customer), shipment!.TrackingReference!);
    }
}
