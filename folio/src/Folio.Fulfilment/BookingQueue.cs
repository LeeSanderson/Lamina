using System.Threading.Channels;
using Lamina.Runtime;

namespace Folio.Fulfilment;

// Bookings waiting for the worker. Each carries the test context it was queued in, since the worker runs in its own.
internal sealed class BookingQueue
{
    private readonly Channel<QueuedBooking> _bookings = Channel.CreateUnbounded<QueuedBooking>(new UnboundedChannelOptions { SingleReader = true });

    internal void Enqueue(Booking booking, TestContextSnapshot context) => _bookings.Writer.TryWrite(new QueuedBooking(booking, context));

    internal IAsyncEnumerable<QueuedBooking> ReadAllAsync(CancellationToken cancellationToken) => _bookings.Reader.ReadAllAsync(cancellationToken);
}

internal sealed record QueuedBooking(Booking Booking, TestContextSnapshot Context);
