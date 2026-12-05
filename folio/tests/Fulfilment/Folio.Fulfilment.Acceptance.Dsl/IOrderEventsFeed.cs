namespace Folio.Fulfilment.Acceptance.Dsl;

// What Commerce tells Fulfilment about orders, sent as Commerce would send it. Implemented by the Drivers project over Kafka, so
// this project never names a messaging type.
public interface IOrderEventsFeed
{
    Task OrderCompletedAsync(string orderId, string customerEmail, int items);
}
