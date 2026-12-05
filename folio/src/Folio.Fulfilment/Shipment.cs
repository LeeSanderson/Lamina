namespace Folio.Fulfilment;

public sealed class Shipment
{
    public Guid Id { get; init; }

    public Guid OrderId { get; init; }

    public required string CustomerEmail { get; init; }

    public int Items { get; init; }

    public ShipmentStatus Status { get; set; }

    public string? CarrierShipmentId { get; set; }

    public string? TrackingReference { get; set; }

    // The test context of the order's event, as W3C baggage, so a booking re-enqueued after a restart stays correlated.
    public required string TestContext { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    internal Booking Booking => new(OrderId, CustomerEmail, Items);

    // False unless the carrier has booked it: a collection can only follow a booking. Collecting again changes nothing.
    internal bool Collect()
    {
        if (Status is not (ShipmentStatus.Booked or ShipmentStatus.Collected))
        {
            return false;
        }

        Status = ShipmentStatus.Collected;
        return true;
    }

    internal void Record(CarrierReply reply)
    {
        switch (reply.Answer)
        {
            case CarrierAnswer.Booked:
                Status = ShipmentStatus.Booked;
                CarrierShipmentId = reply.ShipmentId;
                TrackingReference = reply.TrackingReference;
                break;
            case CarrierAnswer.Refused:
                Status = ShipmentStatus.BookingFailed;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(reply), reply.Answer, "Only the carrier's final answers are recorded.");
        }
    }
}

public enum ShipmentStatus
{
    Queued,
    Booked,
    Collected,
    BookingFailed,
}
