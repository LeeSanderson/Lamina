using System.Globalization;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Folio.Events;

namespace Folio.Fulfilment;

// Publishes straight to Kafka, with no outbox, and waits for the broker. Aspire's producer adds traceparent and the current
// baggage, so the event carries the test context of the carrier's webhook.
internal sealed class ShipmentEventPublisher(IProducer<string, byte[]> producer)
{
    internal async Task PublishCollectedAsync(Shipment shipment, DateTimeOffset occurredAt, CancellationToken cancellationToken)
    {
        var collected = new ShipmentCollected(
            shipment.OrderId,
            shipment.CarrierShipmentId ?? throw Unbooked(shipment),
            shipment.TrackingReference ?? throw Unbooked(shipment),
            shipment.CustomerEmail);

        var message = new Message<string, byte[]>
        {
            Key = shipment.OrderId.ToString(),
            Value = JsonSerializer.SerializeToUtf8Bytes(collected, FolioJson.Options),
            Headers =
            [
                Header(FolioHeaders.EventType, nameof(ShipmentCollected)),
                Header(FolioHeaders.EventId, Guid.CreateVersion7().ToString()),
                Header(FolioHeaders.OccurredAt, occurredAt.ToString("O", CultureInfo.InvariantCulture)),
            ],
        };
        await producer.ProduceAsync(FolioTopics.FulfilmentShipments, message, cancellationToken);
    }

    private static InvalidOperationException Unbooked(Shipment shipment) =>
        new($"The shipment for order {shipment.OrderId} has no carrier booking, so it can't be published as collected.");

    private static Header Header(string name, string value) => new(name, Encoding.UTF8.GetBytes(value));
}
