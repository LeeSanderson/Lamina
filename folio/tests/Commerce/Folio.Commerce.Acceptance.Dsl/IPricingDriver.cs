namespace Folio.Commerce.Acceptance.Dsl;

public interface IPricingDriver
{
    Task SignInAsync(string user);

    Task<PriceOverride> OverridePriceAsync(string bookId, decimal price);
}
