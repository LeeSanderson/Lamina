namespace Folio.Notifications;

// One email waiting to be sent, or already sent. An order gets at most one message of each kind.
public sealed class OutboxMessage
{
    internal const string ShipmentCollected = "shipment-collected";

    public Guid Id { get; init; }

    public Guid OrderId { get; init; }

    // The kind of message, which is also the email gateway's template name.
    public required string Kind { get; init; }

    public required string Recipient { get; init; }

    public required string TrackingReference { get; init; }

    // The test context of the event that queued the message, as W3C baggage, so the send stays correlated.
    public required string TestContext { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public int Attempts { get; set; }

    public DateTimeOffset NextAttemptAt { get; set; }

    public DateTimeOffset? SentAt { get; set; }
}
