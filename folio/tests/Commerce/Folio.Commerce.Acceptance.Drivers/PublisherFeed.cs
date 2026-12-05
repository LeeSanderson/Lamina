using System.Net;
using System.Net.Http.Json;
using Folio.Commerce.Acceptance.Dsl;

namespace Folio.Commerce.Acceptance.Drivers;

// Pushes to the catalogue's publisher webhook as the publisher does: one synchronous POST per change, no authentication.
internal sealed class PublisherFeed(HttpClient catalogue) : IPublisherFeed
{
    private const string Pounds = "GBP";

    public async Task PriceChangedAsync(string isbn, decimal price)
    {
        using var response = await catalogue.PostAsJsonAsync(
            new Uri("webhooks/publisher", UriKind.Relative),
            new PriceChanged("price.changed", isbn, price, Pounds));
        if (response.StatusCode != HttpStatusCode.NoContent)
        {
            throw new InvalidOperationException(
                $"The catalogue answered the publisher's price change for {isbn} with {response.StatusCode:D}, not 204: {await response.Content.ReadAsStringAsync()}");
        }
    }

    private sealed record PriceChanged(string Type, string Isbn, decimal Price, string Currency);
}
