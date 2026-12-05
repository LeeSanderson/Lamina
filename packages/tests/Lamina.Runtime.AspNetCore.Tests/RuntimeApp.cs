using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenTelemetry;

namespace Lamina.Runtime.AspNetCore.Tests;

// A service of the system under test, hosted in memory, with the runtime wired as a Folio service wires it.
internal sealed class RuntimeApp : IAsyncDisposable
{
    internal const string Secret = "s3cret";

    private readonly WebApplication _app;

    private RuntimeApp(WebApplication app, ScopeCapturingLoggerProvider logs)
    {
        _app = app;
        Logs = logs;
        Http = app.GetTestClient();
    }

    public HttpClient Http { get; }

    public ScopeCapturingLoggerProvider Logs { get; }

    internal static async Task<RuntimeApp> StartAsync(bool enabled = true, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development", ApplicationName = "orders" });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Lamina:Runtime:Enabled"] = enabled ? "true" : "false",
            ["Lamina:Runtime:Secret"] = Secret,
        });
        var logs = new ScopeCapturingLoggerProvider();
        builder.Logging.ClearProviders().AddProvider(logs);
        configure?.Invoke(builder);
        builder.AddLaminaRuntime();

        var app = builder.Build();
        app.UseLaminaRuntime();
        app.MapLaminaEndpoints();
        app.MapGet("/context", (ILogger<RuntimeApp> logger) =>
        {
            logger.LogInformation("handled");
            return Baggage.Current.GetBaggage("lamina.test") ?? "none";
        });
        await app.StartAsync(TestContext.Current.CancellationToken);
        return new RuntimeApp(app, logs);
    }

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        await _app.StopAsync(TestContext.Current.CancellationToken);
        await _app.DisposeAsync();
    }
}
