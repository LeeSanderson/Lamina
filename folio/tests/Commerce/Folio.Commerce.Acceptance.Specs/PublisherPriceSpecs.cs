using Lamina.XunitV3;

namespace Folio.Commerce.Acceptance.Specs;

[Channels(FolioChannels.Api, FolioChannels.Web)]
public abstract class PublisherPriceSpecs : FolioSpec
{
    [Fact]
    public async Task PublisherPriceChangeShowsInTheCatalogueBeforeTheCachedPriceExpires()
    {
        await Catalogue.AddBook(ABook("Dune").WithPrice(10.00m));
        await Shopping.AsCustomer("Chris");
        await Shopping.ConfirmPrice("Dune", 10.00m);

        await Publisher.ChangesPrice("Dune", 8.00m);

        await Shopping.ConfirmPrice("Dune", 8.00m);
    }
}
