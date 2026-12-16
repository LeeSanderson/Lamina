namespace Folio.Fulfilment.Acceptance.Dsl;

public sealed record SentEmail(int? Status, string? Template, string? OrderId, string? TrackingReference, bool CarriesTheSpecsTestId);
