using Folio.ServiceDefaults;

namespace Folio.WebBff;

internal static class FolioServiceClients
{
    internal const string SubjectHeader = "X-Folio-Subject";
    internal const string CustomerEmailHeader = "X-Folio-Customer-Email";

    internal static void AddFolioServiceClients(this WebApplicationBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddTransient<UserForwardingHandler>();
        builder.Services.AddHttpClient<CatalogueClient>(client => client.BaseAddress = builder.Configuration.ClientAddress("Catalogue"))
            .AddHttpMessageHandler<UserForwardingHandler>();

        // Placing an order isn't safe to repeat: a retried POST /orders places a second order, and an attempt cut short
        // leaves an order the customer never hears about.
        builder.Services.AddHttpClient<OrderingClient>(client => client.BaseAddress = builder.Configuration.ClientAddress("Ordering"))
            .AddHttpMessageHandler<UserForwardingHandler>()
            .WithoutRetryingUnsafeRequests();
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
