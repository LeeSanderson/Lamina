using System.Diagnostics.CodeAnalysis;
using Lamina.Dsl;
using Shouldly;

namespace Folio.Commerce.Acceptance.Dsl;

// The Fulfilment unit, seen from Commerce: an external party that hears about completed orders.
[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "DSL methods read as domain language in specs.")]
public sealed class FulfilmentDsl(IOrderEventsProbe orders) : LaminaDsl
{
    private const string Pounds = "GBP";

    public async Task ConfirmOrderReceived(decimal total)
    {
        var order = await orders.OrderCompletedAsync(
            Recall(CommerceKeys.Order),
            TimeSpan.FromSeconds(10),
            "Fulfilment should hear that the order is complete");

        order.ShouldSatisfyAllConditions(
            $"the completed order should total {total} {Pounds}",
            () => order.Total.ShouldBe(total),
            () => order.Currency.ShouldBe(Pounds));
    }
}
