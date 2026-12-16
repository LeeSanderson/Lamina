namespace Folio.Commerce.Acceptance.Dsl;

public interface IPublisherFeed
{
    Task PriceChangedAsync(string isbn, decimal price);
}
