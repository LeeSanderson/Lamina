namespace Folio.Commerce.Acceptance.Dsl;

// What Commerce tells the units downstream of it about orders, as Fulfilment would read it. Implemented by the Drivers project
// over Kafka, so this project never names a messaging type.
public interface IOrderEventsProbe
{
    // Waits for Commerce to say the order is complete, and returns what it said.
    Task<CompletedOrder> OrderCompletedAsync(string orderId, TimeSpan within, string because);
}
