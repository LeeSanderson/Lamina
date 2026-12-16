namespace Folio.Notifications;

public sealed class OutboxMessage
{
    internal const string ShipmentCollected = "shipment-collected";

    public Guid Id { get; init; }

    public Guid OrderId { get; init; }

    public required string Kind { get; init; }

    public required string Recipient { get; init; }

    public required string TrackingReference { get; init; }

    public required string TestContext { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public int Attempts { get; set; }

    public DateTimeOffset NextAttemptAt { get; set; }

    public DateTimeOffset? SentAt { get; set; }
}
