using Lamina.XunitV3;

namespace Folio.Fulfilment.Acceptance.Specs;

[Channels(FolioChannels.Api)]
public abstract class ShipmentCollectionSpecs : FulfilmentSpec
{
    [Fact]
    public async Task TheCustomerIsEmailedWhenTheCarrierCollectsTheirShipment()
    {
        await Commerce.CompletesOrder("alice");
        await Shipments.ConfirmBooked("alice");

        await Carrier.CollectsShipment("alice");
        await Email.ConfirmShipmentCollectedSentTo("alice");
    }
}
