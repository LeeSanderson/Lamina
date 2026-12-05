namespace Folio.Fulfilment.Acceptance.Dsl;

// One email the gateway received: what it answered, what the email held, and whether the request carried this spec's test ID as
// baggage.
public sealed record SentEmail(int? Status, string? Template, string? OrderId, string? TrackingReference, bool CarriesTheSpecsTestId);
