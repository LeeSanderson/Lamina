using Folio.Fulfilment.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Http;

namespace Folio.Fulfilment.Acceptance.Drivers;

public static class ApiDrivers
{
    internal const string Fulfilment = "fulfilment";

    /// <summary>
    /// Registers the drivers that act through Fulfilment's own API as <paramref name="channel"/>'s drivers. The API needs no sign-in.
    /// </summary>
    public static LaminaBuilder AddApiDrivers(this LaminaBuilder builder, string channel)
    {
        builder.AddHttpClient(Fulfilment);
        return builder.AddDriver<IShipmentsDriver, ApiShipmentsDriver>(channel);
    }
}
