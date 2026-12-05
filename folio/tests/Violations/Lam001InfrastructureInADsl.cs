namespace Folio.Violations;

public static class Lam001InfrastructureInADsl
{
    public static Uri? BaseAddressOf(Uri url)
    {
        using var client = new HttpClient { BaseAddress = url };
        return client.BaseAddress;
    }
}