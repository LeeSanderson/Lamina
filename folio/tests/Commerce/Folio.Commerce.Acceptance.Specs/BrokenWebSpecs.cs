using Lamina.XunitV3;

namespace Folio.Commerce.Acceptance.Specs;

[Channels(FolioChannels.Web)]
[Trait("Broken", "true")]
public abstract class BrokenWebSpecs : FolioSpec
{
    [Fact(Explicit = true)]
    public async Task OrderNeverConfirmsWithoutThePaymentWebhook()
    {
        await Catalogue.AddBook(ABook("Dune").WithStock(1));

        await Shopping.AsCustomer("Chris");
        await Shopping.PlaceOrder(title: "Dune", card: "visa");

        await Shopping.ConfirmOrderConfirmed();
    }
}
