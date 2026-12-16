namespace Folio.Commerce.Acceptance.Specs;

[Trait("Broken", "true")]
public sealed class BrokenSpecs : FolioSpec
{
    [Fact(Explicit = true)]
    public async Task StockNeverReachesWhatTheSpecExpects()
    {
        await Catalogue.AddBook(ABook("Dune").WithStock(1));

        await Catalogue.ConfirmInStock("Dune", 5);
    }
}
