using System.Globalization;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Folio.Events;

namespace Folio.Ordering;

// Publishes straight to Kafka, with no outbox, and waits for the broker. Aspire's producer adds traceparent and the current
// baggage, so the event carries the test context of the request that confirmed the order.
internal sealed class OrderEventPublisher(IProducer<string, byte[]> producer, TimeProvider time)
{
    private const string Pounds = "GBP";

    internal async Task PublishCompletedAsync(Order order, CancellationToken cancellationToken)
    {
        var customerEmail = order.CustomerEmail
            ?? throw new InvalidOperationException($"Order {order.Id} has no customer email, so it can't be published as completed.");
        var unitPrice = order.Amount / order.Quantity;
        var completed = new OrderCompleted(
            order.Id,
            order.CustomerId,
            customerEmail,
            [new OrderLine(order.BookId, order.Quantity, unitPrice)],
            order.Amount,
            Pounds);

        var message = new Message<string, byte[]>
        {
            Key = order.Id.ToString(),
            Value = JsonSerializer.SerializeToUtf8Bytes(completed, FolioJson.Options),
            Headers =
            [
                Header(FolioHeaders.EventType, nameof(OrderCompleted)),
                Header(FolioHeaders.EventId, Guid.CreateVersion7().ToString()),
                Header(FolioHeaders.OccurredAt, time.GetUtcNow().ToString("O", CultureInfo.InvariantCulture)),
            ],
        };
        await producer.ProduceAsync(FolioTopics.CommerceOrders, message, cancellationToken);
    }

    private static Header Header(string name, string value) => new(name, Encoding.UTF8.GetBytes(value));
}
