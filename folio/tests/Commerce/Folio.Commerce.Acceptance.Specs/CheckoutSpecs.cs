using Lamina.XunitV3;

namespace Folio.Commerce.Acceptance.Specs;

[Channels(FolioChannels.Api, FolioChannels.Web)]
public abstract class CheckoutSpecs : FolioSpec
{
    [Fact]
    public async Task OrderIsRejectedAndStockReleasedWhenPaymentDeclined()
    {
        await Catalogue.AddBook(ABook("Dune").WithStock(1));
        await PaymentProvider.WillDecline(card: "amex");

        await Shopping.AsCustomer("Chris");
        await Shopping.PlaceOrder(title: "Dune", card: "amex");

        await Shopping.ConfirmOrderRejected(reason: "PaymentDeclined");
        await Catalogue.ConfirmInStock("Dune", 1);
    }

    [Fact]
    public async Task OrderIsConfirmedWhenTheProviderConfirmsPaymentByWebhook()
    {
        await Catalogue.AddBook(ABook("Dune").WithStock(2));

        await Shopping.AsCustomer("Chris");
        await Shopping.PlaceOrder(title: "Dune", card: "visa");
        await Shopping.ConfirmOrderPending();

        await PaymentProvider.ConfirmsPayment(card: "visa");

        await Shopping.ConfirmOrderConfirmed();
    }
}
