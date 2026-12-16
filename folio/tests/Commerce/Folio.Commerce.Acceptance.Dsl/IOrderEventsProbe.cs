namespace Folio.Commerce.Acceptance.Dsl;

public interface IOrderEventsProbe
{
    Task<CompletedOrder> OrderCompletedAsync(string orderId, TimeSpan within, string because);
}
