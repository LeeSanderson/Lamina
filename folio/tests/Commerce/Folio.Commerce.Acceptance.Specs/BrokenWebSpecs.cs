using Lamina.XunitV3;

namespace Folio.Commerce.Acceptance.Specs;

// Fails on purpose on the web channel, to show what a failing web spec carries: a Playwright trace, a screenshot, the page's
// URL and the payment stub's journal for that test only (phase 2 acceptance criterion 2). It checks out, so the payment stub
// is used, then waits for a confirmation that never comes because the provider never sends its webhook. Explicit, so a normal
// run leaves it out; run it on its own with: dotnet run -- -trait Broken=true -explicit only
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
