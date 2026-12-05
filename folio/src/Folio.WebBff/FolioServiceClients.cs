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
        builder.Services.AddHttpClient<OrderingClient>(client => client.BaseAddress = builder.Configuration.ClientAddress("Ordering"))
            .AddHttpMessageHandler<UserForwardingHandler>();
    }

    // Inner services trust the BFF to say who the user is; they never see the session cookie or the tokens.
    private sealed class UserForwardingHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user?.FindFirst(BffAuthentication.SubjectClaim)?.Value is { } subject)
            {
                request.Headers.Add(SubjectHeader, subject);
            }

            if (user?.FindFirst(BffAuthentication.EmailClaim)?.Value is { } email)
            {
                request.Headers.Add(CustomerEmailHeader, email);
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
