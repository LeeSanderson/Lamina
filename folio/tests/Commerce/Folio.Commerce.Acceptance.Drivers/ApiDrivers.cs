using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers;

public static class ApiDrivers
{
    internal const string WebBff = "web-bff";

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
