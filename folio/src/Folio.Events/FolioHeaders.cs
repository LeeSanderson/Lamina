namespace Folio.Events;

// Aspire's producer adds traceparent and baggage to these.
public static class FolioHeaders
{
    public static string EventType => "event-type";

    public static string EventId => "event-id";

    // ISO 8601 round-trip ("O").
    public static string OccurredAt => "occurred-at";
}
