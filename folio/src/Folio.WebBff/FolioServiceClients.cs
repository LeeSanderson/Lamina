using Folio.ServiceDefaults;

namespace Folio.WebBff;

internal static class FolioServiceClients
{
    internal const string SubjectHeader = "X-Folio-Subject";
    internal const string CustomerEmailHeader = "X-Folio-Customer-Email";
    internal const string IdempotencyKeyHeader = "Idempotency-Key";

    internal static void AddFolioServiceClients(this WebApplicationBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddTransient<UserForwardingHandler>();
        builder.Services.AddHttpClient<CatalogueClient>(client => client.BaseAddress = builder.Configuration.ClientAddress("Catalogue"))
            .AddHttpMessageHandler<UserForwardingHandler>();

        builder.Services.AddHttpClient<OrderingClient>(client => client.BaseAddress = builder.Configuration.ClientAddress("Ordering"))
            .AddHttpMessageHandler<UserForwardingHandler>()
            .WithoutCuttingAttemptsShort();
    }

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
