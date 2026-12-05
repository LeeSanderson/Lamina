using Lamina.XunitV3;

namespace Folio.Commerce.Acceptance.Specs;

[Channels(FolioChannels.Api, FolioChannels.Web)]
public abstract class PricingSpecs : FolioSpec
{
    [Fact]
    public async Task StaffOverrideAPriceAndCustomersSeeIt()
    {
        await Catalogue.AddBook(ABook("Dune").WithPrice(10.00m));

        await Pricing.AsStaff("Sam");
        await Pricing.OverridePrice("Dune", 7.50m);

        await Shopping.AsCustomer("Chris");
        await Shopping.ConfirmPrice("Dune", 7.50m);
    }

    [Fact]
    public async Task CustomersCannotOverrideAPrice()
    {
        await Catalogue.AddBook(ABook("Dune").WithPrice(10.00m));

        await Pricing.AsCustomer("Chris");
        await Pricing.ConfirmOverrideRefused("Dune");
    }
}
