namespace Lamina.Stubs.Oidc.Issuer;

internal sealed class IssuerClients(IReadOnlyDictionary<string, IssuerClient> clients)
{
    internal string Names => string.Join(", ", clients.Keys.Order(StringComparer.Ordinal));

    internal IEnumerable<string> Ids => clients.Keys;

    internal IssuerClient? Find(string? clientId) => clientId is null ? null : clients.GetValueOrDefault(clientId);
}
