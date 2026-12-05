using System.Diagnostics.CodeAnalysis;
using Lamina.Dsl;
using Shouldly;

namespace Folio.Fulfilment.Acceptance.Dsl;

[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "DSL methods read as domain language in specs.")]
public sealed class EmailDsl(EmailGatewayStub stub) : LaminaDsl
{
    private const string ShipmentCollected = "shipment-collected";

    // The email must carry the spec's test ID, which it only has if Notifications carried the context through its outbox row.
    public Task ConfirmShipmentCollectedSentTo(string customer)
    {
        var email = CustomerEmail.For(Alias(customer));
        var orderId = Recall(FulfilmentKeys.Order(customer));
        var trackingReference = Recall(FulfilmentKeys.TrackingReference(customer));
        return Eventually.Until(
            () => stub.EmailsTo(email),
            sent =>
            {
                var collected = sent.Where(e => string.Equals(e.Template, ShipmentCollected, StringComparison.Ordinal)).ToList();
                var only = collected.ShouldHaveSingleItem($"{customer} should have had one {ShipmentCollected} email");
                only.ShouldSatisfyAllConditions(
                    () => only.OrderId.ShouldBe(orderId),
                    () => only.TrackingReference.ShouldBe(trackingReference),
                    () => only.CarriesTheSpecsTestId.ShouldBeTrue("the email should carry the spec's test ID as baggage"));
            },
            TimeSpan.FromSeconds(10),
            $"{customer} should have been emailed that their shipment was collected, with its order ID and tracking reference");
    }
}
