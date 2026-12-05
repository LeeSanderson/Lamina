using System.Diagnostics.CodeAnalysis;
using Lamina.Dsl;

namespace Folio.Fulfilment.Acceptance.Dsl;

// The Commerce unit, seen from Fulfilment: an external party that completes orders. Specs name the customer, never the order.
[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "DSL methods read as domain language in specs.")]
public sealed class CommerceDsl(IOrderEventsFeed orders) : LaminaDsl
{
    public Task CompletesOrder(string customer) => CompletesOrder(customer, items: 1);

    public async Task CompletesOrder(string customer, int items)
    {
        var orderId = Guid.NewGuid().ToString();
        await orders.OrderCompletedAsync(orderId, CustomerEmail.For(Alias(customer)), items);
        Remember(FulfilmentKeys.Order(customer), orderId);
    }
}
