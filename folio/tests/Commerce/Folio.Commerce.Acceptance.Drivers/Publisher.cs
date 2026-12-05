using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers;

public static class Publisher
{
    internal const string Catalogue = "catalogue";

    /// <summary>
    /// Registers the feed the publisher DSL pushes through: straight to the catalogue's webhook, so the SUT must expose
    /// the <c>catalogue</c> endpoint.
    /// </summary>
    public static LaminaBuilder AddPublisherFeed(this LaminaBuilder builder)
    {
        builder.AddHttpClient<PublisherFeed>(Catalogue);
        builder.Services.AddScoped<IPublisherFeed>(sp => sp.GetRequiredService<PublisherFeed>());
        return builder;
    }
}
