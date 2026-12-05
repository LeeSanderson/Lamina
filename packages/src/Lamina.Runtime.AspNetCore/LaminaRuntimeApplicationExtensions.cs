using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Lamina.Runtime.AspNetCore;

/// <summary>
/// Wires the Lamina runtime into an ASP.NET Core service. Both calls do nothing unless <c>AddLaminaRuntime</c> enabled it.
/// </summary>
public static class LaminaRuntimeApplicationExtensions
{
    private const string BaggageHeader = "baggage";
    private const string TestIdCookie = "lamina-test";
    private const string SecretHeader = "Lamina-Secret";

    /// <summary>
    /// Makes each request's test context current: from its W3C <c>baggage</c> header, else its <c>lamina-test</c> cookie.
    /// Logs written while handling a request with a test ID carry it in a <c>TestId</c> scope. Call it first in the pipeline,
    /// before authentication.
    /// </summary>
    public static IApplicationBuilder UseLaminaRuntime(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (app.ApplicationServices.GetService<LaminaRuntimeSettings>() is null)
        {
            return app;
        }

        var logger = app.ApplicationServices.GetRequiredService<ILoggerFactory>().CreateLogger(LaminaRuntimeState.LoggerCategory);
        return app.Use(async (context, next) =>
        {
            if (TestIdOf(context.Request) is not { } testId)
            {
                await next(context).ConfigureAwait(false);
                return;
            }

            using (TestContextStores.Enter(testId, logger))
            {
                await next(context).ConfigureAwait(false);
            }
        });
    }

    /// <summary>
    /// Maps <c>GET /_lamina/echo</c>, which answers <c>{ "service", "testId" }</c> for the runtime check and calls nothing onward.
    /// It allows anonymous requests, and answers 401 unless the <c>Lamina-Secret</c> header matches <c>Lamina:Runtime:Secret</c>.
    /// </summary>
    public static IEndpointRouteBuilder MapLaminaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (endpoints.ServiceProvider.GetService<LaminaRuntimeSettings>() is not { } settings)
        {
            return endpoints;
        }

        var service = endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().ApplicationName;
        var secret = SHA256.HashData(Encoding.UTF8.GetBytes(settings.Secret));
        var lamina = endpoints.MapGroup("/_lamina")
            .AllowAnonymous()
            .AddEndpointFilter(async (context, next) =>
                HasSecret(context.HttpContext.Request, secret) ? await next(context).ConfigureAwait(false) : TypedResults.Unauthorized());
        lamina.MapGet("/echo", () => TypedResults.Ok(new Echo(service, TestContextStores.CurrentTestId())));
        return endpoints;
    }

    // ASP.NET Core extracts baggage onto the request's Activity only when something listens for it, so the header is read here too.
    private static string? TestIdOf(HttpRequest request) =>
        TestContextStores.CurrentTestId()
        ?? TestContextSnapshot.FromBaggage(string.Join(',', request.Headers[BaggageHeader].Where(value => !string.IsNullOrWhiteSpace(value)))).TestId
        ?? (request.Cookies[TestIdCookie] is { Length: > 0 } cookie ? cookie : null);

    // Hashing first gives equal lengths, so the comparison takes the same time however much of the secret a caller guessed.
    private static bool HasSecret(HttpRequest request, byte[] secret) =>
        request.Headers[SecretHeader].ToString() is { Length: > 0 } sent
        && CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(sent)), secret);

    private sealed record Echo(string Service, string? TestId);
}
