namespace Folio.Fulfilment.Acceptance.Dsl;

// One booking request the carrier received: what it answered, and whether the request carried this spec's test ID as baggage.
public sealed record BookingAttempt(int? Status, bool CarriesTheSpecsTestId);
