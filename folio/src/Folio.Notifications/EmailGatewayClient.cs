using Folio.ServiceDefaults;

namespace Folio.Notifications;

internal sealed class EmailGatewayClient(HttpClient http)
{
    internal async Task<bool> TrySendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(new Uri("messages", UriKind.Relative), message, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception exception) when (IsLostAnswer(exception, cancellationToken))
        {
            return false;
        }
    }

    private static bool IsLostAnswer(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException
        || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested);
}

internal sealed record EmailMessage(string To, string Template, ShipmentCollectedData Data);

internal sealed record ShipmentCollectedData(Guid OrderId, string TrackingReference);

internal static class EmailGatewayRegistration
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);

    internal static void AddEmailGatewayClient(this IHostApplicationBuilder builder)
    {
        var timeout = builder.Configuration.GetValue<TimeSpan?>("EmailGateway:Timeout") ?? DefaultTimeout;
        builder.Services.AddHttpClient<EmailGatewayClient>(http =>
        {
            http.BaseAddress = builder.Configuration.ClientAddress("EmailGateway");
            http.Timeout = timeout;
        }).WithoutResilience();
    }
}
