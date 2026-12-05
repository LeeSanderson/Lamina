using System.Globalization;
using Folio.Fulfilment.Acceptance.Dsl;
using Lamina.Drivers.Kafka;

namespace Folio.Fulfilment.Acceptance.Drivers;

// Sends Commerce's order events as Commerce would: to the topic, by name, from this suite's own copy of the event, never
// Folio.Events. A breaking change to the event then fails here as it would fail Commerce.
internal sealed class KafkaOrderEventsFeed(SutKafka kafka) : IOrderEventsFeed
{
    private const string OrdersTopic = "folio.commerce.orders";
    private const string EventTypeHeader = "event-type";
    private const string EventIdHeader = "event-id";
    private const string OrderCompletedType = "OrderCompleted";
    private const string Pounds = "GBP";
    private const decimal LinePrice = 7.50m;

    public Task OrderCompletedAsync(string orderId, string customerEmail, int items)
    {
        var id = Guid.Parse(orderId, CultureInfo.InvariantCulture);
        var lines = Enumerable.Range(0, items).Select(_ => new OrderLine(Guid.NewGuid(), 1, LinePrice)).ToList();
        var completed = new OrderCompleted(id, Guid.NewGuid(), customerEmail, lines, LinePrice * items, Pounds);
        var headers = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [EventTypeHeader] = OrderCompletedType,
            [EventIdHeader] = Guid.CreateVersion7().ToString(),
        };
        return kafka.PublishAsync(OrdersTopic, orderId, completed, headers, TimeProvider.System.GetUtcNow());
    }

    // Everything Fulfilment requires of the event: it reads every field.
    private sealed record OrderCompleted(Guid OrderId, Guid CustomerId, string CustomerEmail, IReadOnlyList<OrderLine> Lines, decimal Total, string Currency);

    private sealed record OrderLine(Guid BookId, int Quantity, decimal UnitPrice);
}
