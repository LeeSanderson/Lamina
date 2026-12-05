using Microsoft.Extensions.Configuration;

namespace Lamina.Sut.Deployed;

internal sealed class DeployedSutProvider(IConfiguration configuration, TimeSpan readyTimeout) : ISutProvider
{
    private const string Section = "Lamina:Sut:Deployed";

    public Task<ISystemUnderTest> StartAsync(CancellationToken ct)
    {
        var deployed = configuration.GetSection(Section);
        var endpoints = deployed.GetSection("Endpoints").GetChildren()
            .ToDictionary(e => e.Key, ParseEndpoint, StringComparer.Ordinal);
        if (endpoints.Count == 0)
        {
            throw new InvalidOperationException(
                $"Lamina:Sut:Provider is 'deployed', but {Section}:Endpoints has no endpoints. Add a URL for each endpoint the suite uses, such as {Section}:Endpoints:web-bff.");
        }

        var readiness = deployed.GetSection("Readiness").GetChildren()
            .ToDictionary(r => r.Key, r => r.Value ?? string.Empty, StringComparer.Ordinal);
        if (readiness.Keys.FirstOrDefault(name => !endpoints.ContainsKey(name)) is { } name)
        {
            throw new InvalidOperationException(
                $"{Section}:Readiness:{name} has no matching endpoint. Add {Section}:Endpoints:{name}. Known: {string.Join(", ", endpoints.Keys.Order(StringComparer.Ordinal))}.");
        }

        var connectionStrings = deployed.GetSection("ConnectionStrings").GetChildren()
            .ToDictionary(c => c.Key, ReadConnectionString, StringComparer.Ordinal);

        var metadata = new Dictionary<string, string>(StringComparer.Ordinal) { ["provider"] = "deployed" };
        foreach (var entry in deployed.GetSection("Metadata").GetChildren())
        {
            metadata[entry.Key] = entry.Value ?? string.Empty;
        }

        return Task.FromResult<ISystemUnderTest>(new DeployedSut(endpoints, connectionStrings, readiness, metadata, readyTimeout));
    }

    private static string ReadConnectionString(IConfigurationSection connectionString) =>
        string.IsNullOrWhiteSpace(connectionString.Value)
            ? throw new InvalidOperationException($"{connectionString.Path} is empty. Set it to the connection string, or remove it.")
            : connectionString.Value;

    private static Uri ParseEndpoint(IConfigurationSection endpoint) =>
        Uri.TryCreate(endpoint.Value, UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
            ? url
            : throw new InvalidOperationException($"{endpoint.Path} is '{endpoint.Value}', which is not an absolute http or https URL.");
}
