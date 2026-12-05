namespace Folio.Commerce.Acceptance.Dsl;

// The publisher's push to Folio, as the publisher sends it. Implemented by the Drivers project over HTTP, so this project
// never names an HTTP type.
public interface IPublisherFeed
{
    Task PriceChangedAsync(string isbn, decimal price);
}
