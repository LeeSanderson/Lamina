using Microsoft.EntityFrameworkCore;

namespace Folio.Fulfilment;

internal static class CarrierWebhookEndpoints
{
    private const string ShipmentCollected = "shipment.collected";

    internal static void MapCarrierWebhookEndpoints(this IEndpointRouteBuilder app) =>
        app.MapPost("/webhooks/carrier", ReceiveAsync);

    // The carrier posts {type, shipmentId, reference, occurredAt} as a shipment moves. Only a collection is acted on. The carrier
    // redelivers until it gets a 2xx, so every collected webhook for a collected shipment emits ShipmentCollected again, and
    // Notifications drops the duplicates.
    private static async Task<IResult> ReceiveAsync(
        CarrierWebhook webhook,
        FulfilmentDbContext db,
        ShipmentEventPublisher publisher,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(webhook.Type, ShipmentCollected, StringComparison.Ordinal))
        {
            return Results.Ok();
        }

        if (string.IsNullOrWhiteSpace(webhook.ShipmentId) || webhook.OccurredAt is not { } occurredAt)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>(StringComparer.Ordinal) { ["webhook"] = [$"A {ShipmentCollected} webhook needs a shipmentId and occurredAt."] });
        }

        var shipment = await db.Shipments.SingleOrDefaultAsync(s => s.CarrierShipmentId == webhook.ShipmentId, cancellationToken);
        if (shipment is null)
        {
            return Results.NotFound();
        }

        if (!shipment.Collect())
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: $"Shipment {webhook.ShipmentId} is {shipment.Status}, so it can't be collected.");
        }

        await db.SaveChangesAsync(cancellationToken);
        await publisher.PublishCollectedAsync(shipment, occurredAt, cancellationToken);
        return Results.Ok();
    }

    internal sealed record CarrierWebhook(string? Type, string? ShipmentId, string? Reference, DateTimeOffset? OccurredAt);
}
