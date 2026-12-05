using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers;

public static class ApiDrivers
{
    internal const string WebBff = "web-bff";

    /// <summary>
    /// Registers the drivers that act through the Web BFF's API as <paramref name="channel"/>'s drivers. They sign in through
    /// the BFF's real code flow, with a cookie-jar session per user.
    /// </summary>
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
