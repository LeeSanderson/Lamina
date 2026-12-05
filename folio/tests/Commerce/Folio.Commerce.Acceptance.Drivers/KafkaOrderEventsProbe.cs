using Folio.Commerce.Acceptance.Dsl;
using Lamina.Drivers.Kafka;

namespace Folio.Commerce.Acceptance.Drivers;

// Reads Commerce's order events as a real consumer would: from the topic, by name, into this suite's own copy of the event,
// never Folio.Events. A breaking change to the event then fails here as it would fail Fulfilment.
internal sealed class KafkaOrderEventsProbe(SutKafka kafka) : IOrderEventsProbe
{
    private const string OrdersTopic = "folio.commerce.orders";
    private const string EventTypeHeader = "event-type";
    private const string OrderCompletedType = "OrderCompleted";

    public async Task<CompletedOrder> OrderCompletedAsync(string orderId, TimeSpan within, string because)
    {
        var record = await kafka.ExpectAsync<OrderCompleted>(
            OrdersTopic,
            r => string.Equals(r.Header(EventTypeHeader), OrderCompletedType, StringComparison.Ordinal)
                && string.Equals(r.Key, orderId, StringComparison.OrdinalIgnoreCase),
            within,
            because);
        return new CompletedOrder(record.Value.OrderId.ToString(), record.Value.Total, record.Value.Currency);
    }

    // Only the fields this suite reads.
    private sealed record OrderCompleted(Guid OrderId, decimal Total, string Currency);
}
