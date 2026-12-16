using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Playwright;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers.Web;

public static class WebDrivers
{
    internal const string WebBff = "web-bff";

    public static LaminaBuilder AddWebDrivers(this LaminaBuilder builder, string channel)
    {
        builder.AddPlaywright().RequireEndpoint(WebBff);
        builder.Services.AddScoped<WebSessions>();
        return builder
            .AddDriver<IShoppingDriver, WebShoppingDriver>(channel)
            .AddDriver<IPricingDriver, WebPricingDriver>(channel);
    }
}
