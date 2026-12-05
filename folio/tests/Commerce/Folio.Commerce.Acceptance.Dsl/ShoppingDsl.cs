using System.Diagnostics.CodeAnalysis;
using Lamina.Dsl;
using Shouldly;

namespace Folio.Commerce.Acceptance.Dsl;

[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "DSL methods read as domain language in specs.")]
public sealed class ShoppingDsl(IShoppingDriver driver, IdentityStub identity) : LaminaDsl
{
    private const string Pending = "Pending";
    private const string Confirmed = "Confirmed";
    private const string Rejected = "Rejected";
    private const string CustomerRole = "customer";
    private const string StaffRole = "staff";

    public Task AsCustomer(string name) => SignInAs(name, CustomerRole);

    public Task AsStaff(string name) => SignInAs(name, StaffRole);

    public async Task PlaceOrder(string title, string card)
    {
        var orderId = await driver.PlaceOrderAsync(Recall(CommerceKeys.BookId(title)), 1, Alias(card));
        Remember(CommerceKeys.Order, orderId);
    }

    public async Task ConfirmOrderPending()
    {
        var order = await driver.ReadOrderAsync(Recall(CommerceKeys.Order));
        order.Status.ShouldBe(Pending, "the order should be waiting for its payment");
    }

    public Task ConfirmOrderConfirmed()
    {
        var orderId = Recall(CommerceKeys.Order);
        return Eventually.Until(
            () => driver.ReadOrderAsync(orderId),
            order => order.Status.ShouldBe(Confirmed),
            TimeSpan.FromSeconds(10),
            $"the order should be {Confirmed}");
    }

    public Task ConfirmPrice(string title, decimal price)
    {
        var bookId = Recall(CommerceKeys.BookId(title));
        return Eventually.Until(
            () => driver.ReadPriceAsync(bookId),
            shown => shown.ShouldBe(price),
            TimeSpan.FromSeconds(5),
            $"{title} should cost {price}");
    }

    private async Task SignInAs(string name, string role)
    {
        var user = Alias(name);
        await identity.WillSignIn(user, [role]);
        await driver.SignInAsync(user);
    }

    public async Task ConfirmOrderRejected(string reason)
    {
        var order = await driver.ReadOrderAsync(Recall(CommerceKeys.Order));
        order.ShouldSatisfyAllConditions(
            $"the order should be {Rejected} with {reason}",
            () => order.Status.ShouldBe(Rejected),
            () => order.Reason.ShouldBe(reason));
    }
}
