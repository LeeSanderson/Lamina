using Folio.Fulfilment.Acceptance.Dsl;
using Lamina;
using Lamina.Drivers.Http;

namespace Folio.Fulfilment.Acceptance.Drivers;

public static class ApiDrivers
{
    internal const string Fulfilment = "fulfilment";

    public static LaminaBuilder AddApiDrivers(this LaminaBuilder builder, string channel)
    {
        builder.AddHttpClient(Fulfilment);
        return builder.AddDriver<IShipmentsDriver, ApiShipmentsDriver>(channel);
    }
}
