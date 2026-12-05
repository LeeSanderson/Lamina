namespace Folio.Commerce.Acceptance.Dsl;

// Acts as the spec's actor, the same user the shopping driver acts as: whoever signed in last through either.
public interface IPricingDriver
{
    // Signs in through the real sign-in flow; the identity provider must already expect the user.
    Task SignInAsync(string user);

    Task<PriceOverride> OverridePriceAsync(string bookId, decimal price);
}
