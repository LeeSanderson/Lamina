namespace Lamina.Stubs.Oidc.Issuer;

// A relying party, configured once at start-up from Issuer:Clients:<n>. Redirect URIs match exactly, as OIDC requires.
internal sealed record IssuerClient(string ClientId, string ClientSecret, IReadOnlyList<string> RedirectUris, IReadOnlyList<string> PostLogoutRedirectUris)
{
    internal const string Section = "Issuer:Clients";

    internal static IReadOnlyDictionary<string, IssuerClient> Read(IConfiguration configuration)
    {
        var clients = new Dictionary<string, IssuerClient>(StringComparer.Ordinal);
        foreach (var entry in configuration.GetSection(Section).GetChildren())
        {
            var client = new IssuerClient(
                entry["ClientId"] ?? "",
                entry["ClientSecret"] ?? "",
                Uris(entry, "RedirectUris"),
                Uris(entry, "PostLogoutRedirectUris"));
            client.Validate($"{Section}:{entry.Key}");
            if (!clients.TryAdd(client.ClientId, client))
            {
                throw new InvalidOperationException($"The OIDC issuer can't start: client '{client.ClientId}' is configured twice in {Section}.");
            }
        }

        return clients.Count > 0
            ? clients
            : throw new InvalidOperationException(
                $"The OIDC issuer can't start: no clients are configured. Set {Section}:0:ClientId, :ClientSecret and :RedirectUris:0.");
    }

    private void Validate(string where)
    {
        if (Problem() is { } problem)
        {
            throw new InvalidOperationException($"The OIDC issuer can't start: {where} {problem}.");
        }
    }

    private string? Problem()
    {
        if (string.IsNullOrWhiteSpace(ClientId))
        {
            return "has no ClientId";
        }

        if (string.IsNullOrWhiteSpace(ClientSecret))
        {
            return $"(client '{ClientId}') has no ClientSecret";
        }

        if (RedirectUris.Count == 0)
        {
            return $"(client '{ClientId}') has no RedirectUris";
        }

        return RedirectUris.Concat(PostLogoutRedirectUris).FirstOrDefault(uri => !Uri.TryCreate(uri, UriKind.Absolute, out _)) is { } relative
            ? $"(client '{ClientId}') has a redirect URI that isn't absolute: '{relative}'"
            : null;
    }

    private static string[] Uris(IConfigurationSection entry, string name) =>
        [.. entry.GetSection(name).GetChildren().Select(uri => uri.Value).OfType<string>().Where(uri => uri.Length > 0)];
}
