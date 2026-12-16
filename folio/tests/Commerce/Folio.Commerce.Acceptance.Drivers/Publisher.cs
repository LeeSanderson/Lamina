using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers;

public static class Publisher
{
    internal const string Catalogue = "catalogue";

    public static LaminaBuilder AddPublisherFeed(this LaminaBuilder builder)
    {
        builder.AddHttpClient<PublisherFeed>(Catalogue);
        builder.Services.AddScoped<IPublisherFeed>(sp => sp.GetRequiredService<PublisherFeed>());
        return builder;
    }
}
