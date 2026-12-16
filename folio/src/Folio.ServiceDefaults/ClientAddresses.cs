using Microsoft.Extensions.Configuration;

namespace Folio.ServiceDefaults;

public static class ClientAddresses
{
    public static Uri ClientAddress(this IConfiguration configuration, string service) =>
        new(configuration.GetRequiredSection($"Clients:{service}").Value!);
}
