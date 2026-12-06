using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers;

public static class ApiDrivers
{
    internal const string WebBff = "web-bff";

    // The drivers sign in through the BFF's real code flow, with a cookie-jar session per user.
    public static LaminaBuilder AddApiDrivers(this LaminaBuilder builder, string channel)
    {
        builder.AddHttpClient(WebBff);
        builder.Services.AddScoped<ApiSession>();
        builder.Services.AddScoped<WebBffClient>();
        return builder
            .AddDriver<ICatalogueDriver, ApiCatalogueDriver>(channel)
            .AddDriver<IShoppingDriver, ApiShoppingDriver>(channel)
            .AddDriver<IPricingDriver, ApiPricingDriver>(channel);
    }
}
