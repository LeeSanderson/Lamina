using Microsoft.EntityFrameworkCore;

namespace Folio.Fulfilment;

internal static class ShipmentEndpoints
{
    internal static void MapShipmentEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/shipments/{orderId:guid}", ReadAsync);

    private static async Task<IResult> ReadAsync(Guid orderId, FulfilmentDbContext db, CancellationToken cancellationToken)
    {
        var shipment = await db.Shipments.AsNoTracking().SingleOrDefaultAsync(s => s.OrderId == orderId, cancellationToken);
        return shipment is null
            ? Results.NotFound()
            : Results.Ok(new ShipmentView(shipment.Status.ToString(), shipment.TrackingReference));
    }

    internal sealed record ShipmentView(string Status, string? TrackingReference);
}
