using Folio.ServiceDefaults;

namespace Folio.Notifications;

// Sends emails through the gateway: POST /messages {to, template, data}. Any 2xx means the gateway took the message.
internal sealed class EmailGatewayClient(HttpClient http)
{
    // False when the gateway didn't take the message: any other status, a timeout or no answer.
    internal async Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken)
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
        var client = builder.Services.AddHttpClient<EmailGatewayClient>(http =>
        {
            http.BaseAddress = builder.Configuration.ClientAddress("EmailGateway");
            http.Timeout = timeout;
        });

        // The dispatcher owns every retry, with its own back-off that never gives up; the standard resilience handler would retry
        // inside each attempt and hide the gateway's answers from it.
#pragma warning disable EXTEXP0001 // RemoveAllResilienceHandlers is experimental; it is the only way to opt one client out of ConfigureHttpClientDefaults.
        client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
    }
}
