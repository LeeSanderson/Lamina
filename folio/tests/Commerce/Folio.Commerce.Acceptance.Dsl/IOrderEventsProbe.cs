namespace Folio.Commerce.Acceptance.Dsl;

// What Commerce tells the units downstream of it about orders, as Fulfilment would read it. Implemented by the Drivers project
// over Kafka, so this project never names a messaging type.
public interface IOrderEventsProbe
{
    Task<CompletedOrder> OrderCompletedAsync(string orderId, TimeSpan within, string because);
}
