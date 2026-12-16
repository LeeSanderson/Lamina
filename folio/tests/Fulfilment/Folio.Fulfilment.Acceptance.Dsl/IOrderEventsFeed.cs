namespace Folio.Fulfilment.Acceptance.Dsl;

public interface IOrderEventsFeed
{
    Task OrderCompletedAsync(string orderId, string customerEmail, int items);
}
