using System.Diagnostics.CodeAnalysis;
using Lamina.Dsl;

namespace Folio.Commerce.Acceptance.Dsl;

// The publisher upstream of the catalogue: it pushes price changes for the titles it publishes, by ISBN.
[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "DSL methods read as domain language in specs.")]
public sealed class PublisherDsl(IPublisherFeed feed) : LaminaDsl
{
    public Task ChangesPrice(string title, decimal price) => feed.PriceChangedAsync(Recall(CommerceKeys.Isbn(title)), price);
}
