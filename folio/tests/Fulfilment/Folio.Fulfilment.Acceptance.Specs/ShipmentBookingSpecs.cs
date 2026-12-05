using Lamina.XunitV3;

namespace Folio.Fulfilment.Acceptance.Specs;

[Channels(FolioChannels.Api)]
public abstract class ShipmentBookingSpecs : FulfilmentSpec
{
    [Fact]
    public async Task BookingIsRetriedWithBackOffWhileTheCarrierReturns503()
    {
        await Carrier.IsUnavailableFor("alice", attempts: 3);
        await Commerce.CompletesOrder("alice");

        await Shipments.ConfirmBooked("alice");
        await Carrier.ConfirmBookingAttempts("alice", 4);
    }
}
