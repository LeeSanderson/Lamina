using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Lamina.Runtime.Kafka.Tests;

// A running host with the runtime enabled, as in a SUT's acceptance build: the restore does nothing without one.
internal sealed class RuntimeHost : IAsyncDisposable
{
    private readonly IHost _host;

    private RuntimeHost(IHost host) => _host = host;

    public IServiceProvider Services => _host.Services;

    internal static async Task<RuntimeHost> StartEnabledAsync(ILoggerProvider? logs = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Lamina:Runtime:Enabled"] = "true",
            ["Lamina:Runtime:Secret"] = "s3cret",
        });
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

// The runtime's state is per process, as it is in a SUT, so these tests share one collection and never run in parallel.
[CollectionDefinition]
public sealed class RuntimeStateCollection;
