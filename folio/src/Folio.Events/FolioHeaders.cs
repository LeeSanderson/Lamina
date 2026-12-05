namespace Folio.Events;

// The headers every Folio event carries, besides the traceparent and baggage that Aspire's producer writes. Time lives only in
// occurred-at: Folio never sets the broker timestamp.
public static class FolioHeaders
{
    // The event's record name, such as OrderCompleted.
    public static string EventType => "event-type";

    // A Guid v7, fresh for every publish.
    public static string EventId => "event-id";

    // When the business fact happened, from TimeProvider, in ISO 8601 round-trip ("O") format.
    public static string OccurredAt => "occurred-at";
}
