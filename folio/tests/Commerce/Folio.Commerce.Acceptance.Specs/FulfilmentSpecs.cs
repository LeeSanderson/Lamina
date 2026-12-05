using Lamina.XunitV3;

namespace Folio.Commerce.Acceptance.Specs;

[Channels(FolioChannels.Api)]
public abstract class FulfilmentSpecs : FolioSpec
{
    [Fact]
    public async Task PlacingAnOrderEmitsOrderCompletedWithTheRightTotal()
    {
        await Shopping.AsStaff("Sam");
        await Catalogue.AddBook(ABook("Dune").WithPrice(12.50m));

        await Shopping.AsCustomer("Chris");
        await Shopping.PlaceOrder(title: "Dune", card: "visa");
        await PaymentProvider.ConfirmsPayment(card: "visa");

        await Fulfilment.ConfirmOrderReceived(total: 12.50m);
    }
}
