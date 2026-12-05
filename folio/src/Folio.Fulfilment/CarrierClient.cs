using System.Text.Json;
using Folio.ServiceDefaults;

namespace Folio.Fulfilment;

// Books shipments with the carrier: POST /shipments {reference, recipient: {email}, items}, answered 201 {shipmentId, trackingReference}.
// Bookings carry no delivery address: OrderCompleted has none.
internal sealed class CarrierClient(HttpClient http)
{
    internal async Task<CarrierReply> BookAsync(Booking booking, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(
                new Uri("shipments", UriKind.Relative),
                new BookingRequest(booking.OrderId.ToString(), new Recipient(booking.RecipientEmail), booking.Items),
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return await ReadBookedAsync(response, cancellationToken);
            }

            return IsClientError(response) ? CarrierReply.Refused : CarrierReply.Unavailable;
        }
        catch (Exception exception) when (IsLostAnswer(exception, cancellationToken))
        {
            return CarrierReply.Unavailable;
        }
    }

    private static bool IsClientError(HttpResponseMessage response) => response.StatusCode is >= System.Net.HttpStatusCode.BadRequest and < System.Net.HttpStatusCode.InternalServerError;

    private static bool IsLostAnswer(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException
        || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested);

    private static async Task<CarrierReply> ReadBookedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var booked = await response.Content.ReadFromJsonAsync<BookedShipment>(cancellationToken);
            return booked is { ShipmentId: { Length: > 0 } shipmentId, TrackingReference: { Length: > 0 } trackingReference }
                ? new CarrierReply(CarrierAnswer.Booked, shipmentId, trackingReference)
                : CarrierReply.Unavailable;
        }
        catch (JsonException)
        {
            return CarrierReply.Unavailable;
        }
    }

    private sealed record BookingRequest(string Reference, Recipient Recipient, int Items);

    private sealed record Recipient(string Email);

    private sealed record BookedShipment(string? ShipmentId, string? TrackingReference);
}

internal sealed record Booking(Guid OrderId, string RecipientEmail, int Items);

internal sealed record CarrierReply(CarrierAnswer Answer, string? ShipmentId, string? TrackingReference)
{
    internal static CarrierReply Unavailable { get; } = new(CarrierAnswer.Unavailable, ShipmentId: null, TrackingReference: null);

    internal static CarrierReply Refused { get; } = new(CarrierAnswer.Refused, ShipmentId: null, TrackingReference: null);
}

internal enum CarrierAnswer
{
    Booked,
    Refused,
    Unavailable,
}

internal static class CarrierRegistration
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);

    internal static void AddCarrierClient(this IHostApplicationBuilder builder)
    {
        var timeout = builder.Configuration.GetValue<TimeSpan?>("Carrier:Timeout") ?? DefaultTimeout;
        var client = builder.Services.AddHttpClient<CarrierClient>(http =>
        {
            http.BaseAddress = builder.Configuration.ClientAddress("Carrier");
            http.Timeout = timeout;
        });

        // The booking worker owns every retry, with its own back-off that never gives up; the standard resilience handler
        // would retry inside each attempt and hide the carrier's answers from it.
#pragma warning disable EXTEXP0001 // RemoveAllResilienceHandlers is experimental; it is the only way to opt one client out of ConfigureHttpClientDefaults.
        client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
    }
}
