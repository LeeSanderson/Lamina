using System.Diagnostics.CodeAnalysis;
using Lamina.Dsl;
using Shouldly;

namespace Folio.Commerce.Acceptance.Dsl;

// Setting the catalogue's prices by hand, as the spec's actor on the spec's channel. Split from the pinned CatalogueDsl,
// because who may override a price is the behaviour under test.
[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "DSL methods read as domain language in specs.")]
public sealed class PricingDsl(IPricingDriver driver, IdentityStub identity) : LaminaDsl
{
    private const string CustomerRole = "customer";
    private const string StaffRole = "staff";
    private const decimal AttemptedPrice = 0.01m;

    public Task AsStaff(string name) => SignInAs(name, StaffRole);

    public Task AsCustomer(string name) => SignInAs(name, CustomerRole);

    public async Task OverridePrice(string title, decimal price)
    {
        var outcome = await driver.OverridePriceAsync(Recall(CommerceKeys.BookId(title)), price);
        outcome.ShouldBe(PriceOverride.Applied, $"the override of {title}'s price to {price} should be applied");
    }

    public async Task ConfirmOverrideRefused(string title)
    {
        var outcome = await driver.OverridePriceAsync(Recall(CommerceKeys.BookId(title)), AttemptedPrice);
        outcome.ShouldBe(PriceOverride.Refused, $"the override of {title}'s price should be refused");
    }

    private async Task SignInAs(string name, string role)
    {
        var user = Alias(name);
        await identity.WillSignIn(user, [role]);
        await driver.SignInAsync(user);
    }
}
