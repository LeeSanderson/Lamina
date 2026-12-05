using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Playwright;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers.Web;

public static class WebDrivers
{
    internal const string WebBff = "web-bff";

    /// <summary>
    /// Registers the drivers that act through Folio's web app, served by the Web BFF, as <paramref name="channel"/>'s
    /// drivers. Each signed-in user has their own browser context. The catalogue has no web driver: it is only arranged.
    /// </summary>
    public static LaminaBuilder AddWebDrivers(this LaminaBuilder builder, string channel)
    {
        builder.AddPlaywright().RequireEndpoint(WebBff);
        builder.Services.AddScoped<WebSessions>();
        return builder
            .AddDriver<IShoppingDriver, WebShoppingDriver>(channel)
            .AddDriver<IPricingDriver, WebPricingDriver>(channel);
    }
}
