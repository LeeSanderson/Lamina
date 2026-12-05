using Folio.ServiceDefaults;
using Microsoft.Extensions.Http.Resilience;

namespace Folio.WebBff;

internal static class FolioServiceClients
{
    internal const string SubjectHeader = "X-Folio-Subject";
    internal const string CustomerEmailHeader = "X-Folio-Customer-Email";
    private const int CircuitBreakerSamplingAttempts = 2;

    internal static void AddFolioServiceClients(this WebApplicationBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddTransient<UserForwardingHandler>();
        builder.Services.AddHttpClient<CatalogueClient>(client => client.BaseAddress = builder.Configuration.ClientAddress("Catalogue"))
            .AddHttpMessageHandler<UserForwardingHandler>();
        var ordering = builder.Services.AddHttpClient<OrderingClient>(client => client.BaseAddress = builder.Configuration.ClientAddress("Ordering"))
            .AddHttpMessageHandler<UserForwardingHandler>();

        // Placing an order isn't safe to repeat: a retried POST /orders places a second order. So Ordering's unsafe
        // requests are never retried, and an attempt may take the whole request's time, since cutting it short would
        // leave an order the customer never hears about.
#pragma warning disable EXTEXP0001 // RemoveAllResilienceHandlers is experimental; it is the only way to replace the handler ConfigureHttpClientDefaults adds.
        ordering.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
        ordering.AddStandardResilienceHandler(options =>
        {
            options.Retry.DisableForUnsafeHttpMethods();
            options.AttemptTimeout.Timeout = options.TotalRequestTimeout.Timeout;
            options.CircuitBreaker.SamplingDuration = options.AttemptTimeout.Timeout * CircuitBreakerSamplingAttempts;
        });
    }

    // Inner services trust the BFF to say who the user is; they never see the session cookie or the tokens. A request
    // that passes through more than once, as a retry does, still names the user once.
    private sealed class UserForwardingHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var user = httpContextAccessor.HttpContext?.User;
            Forward(request, SubjectHeader, user?.FindFirst(BffAuthentication.SubjectClaim)?.Value);
            Forward(request, CustomerEmailHeader, user?.FindFirst(BffAuthentication.EmailClaim)?.Value);
            return base.SendAsync(request, cancellationToken);
        }

        private static void Forward(HttpRequestMessage request, string header, string? value)
        {
            request.Headers.Remove(header);
            if (value is not null)
            {
                request.Headers.Add(header, value);
            }
        }
    }
}
