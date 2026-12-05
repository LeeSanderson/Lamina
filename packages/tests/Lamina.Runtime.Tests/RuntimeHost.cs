using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Lamina.Runtime.Tests;

internal sealed class RuntimeHost : IAsyncDisposable
{
    private readonly IHost _host;

    private RuntimeHost(IHost host) => _host = host;

    public IServiceProvider Services => _host.Services;

    internal static HostApplicationBuilder Builder(string environment, string? enabled, string? secret)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = environment });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Lamina:Runtime:Enabled"] = enabled,
            ["Lamina:Runtime:Secret"] = secret,
        });
        return builder;
    }

    internal static async Task<RuntimeHost> StartEnabledAsync(ILoggerProvider? logs = null)
    {
        var builder = Builder(Environments.Development, enabled: "true", secret: "s3cret");
        builder.Services.AddLogging(logging =>
        {
            if (logs is not null)
            {
                logging.AddProvider(logs);
            }
        });
        builder.AddLaminaRuntime();
        var host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken);
        return new RuntimeHost(host);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync(TestContext.Current.CancellationToken);
        _host.Dispose();
    }
}
