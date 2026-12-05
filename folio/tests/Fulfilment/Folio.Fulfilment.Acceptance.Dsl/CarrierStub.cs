using System.Diagnostics.CodeAnalysis;
using Lamina;
using Lamina.Stubs.WireMock;

namespace Folio.Fulfilment.Acceptance.Dsl;

// Fulfilment books a shipment with POST /shipments {reference (the order ID), recipient: {email}, items}; spec rules key on the
// aliased recipient email. By default the carrier books it: 201 {shipmentId, trackingReference}.
[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "Domain verbs, named by Plan.md §8 (IsUnavailableFor).")]
public sealed class CarrierStub : WireMockStub
{
    private const string ShipmentsPath = "/shipments";
    private const string BaggageHeader = "baggage";
    private const int Created = 201;
    private const int ServiceUnavailable = 503;

    private static readonly Guid BookAnyShipmentId = new("f0110000-0000-4000-8000-00000000ca01");

    protected override string Resource => "carrier";

    public Task IsUnavailableFor(string recipientEmail, int attempts) =>
        When(Booking(recipientEmail)).WillFail(ServiceUnavailable, attempts);

    public async Task<IReadOnlyList<BookingAttempt>> BookingAttempts(string recipientEmail) =>
        [.. (await Journal(Booking(recipientEmail))).Select(e => new BookingAttempt(
            e.Status,
            string.Equals(LaminaBaggage.TestId(e.Header(BaggageHeader)), TestId, StringComparison.Ordinal)))];

    protected override Task InstallDefaults() =>
        Default(
            BookAnyShipmentId,
            Post(ShipmentsPath),
            new StubResponse(Created, new { shipmentId = "shp_{{Random Type=\"Guid\"}}", trackingReference = "TRK-{{Random Type=\"Integer\" Min=10000000 Max=99999999}}" })
            {
                Templated = true,
            });

    private static StubRequest Booking(string recipientEmail) => Post(ShipmentsPath).WithBodyField("recipient.email", recipientEmail);
}
