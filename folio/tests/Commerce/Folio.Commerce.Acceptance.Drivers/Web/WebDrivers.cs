using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Playwright;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers.Web;

public static class WebDrivers
{
    internal const string WebBff = "web-bff";

    // The catalogue has no web driver: it is only ever arranged, and arrangement always runs on the default channel.
    public static LaminaBuilder AddWebDrivers(this LaminaBuilder builder, string channel)
    {
        builder.AddPlaywright().RequireEndpoint(WebBff);
        builder.Services.AddScoped<WebSessions>();
        return builder
            .AddDriver<IShoppingDriver, WebShoppingDriver>(channel)
            .AddDriver<IPricingDriver, WebPricingDriver>(channel);
    }
}
