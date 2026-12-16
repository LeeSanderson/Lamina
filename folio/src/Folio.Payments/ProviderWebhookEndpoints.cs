using Microsoft.EntityFrameworkCore;

namespace Folio.Payments;

internal static class ProviderWebhookEndpoints
{
    private const string PaymentSucceeded = "payment.succeeded";
    private const int MaxConfirmAttempts = 3;

    internal static void MapProviderWebhookEndpoints(this IEndpointRouteBuilder app) =>
        app.MapPost("/webhooks/payment-provider", ReceiveAsync);

    private static async Task<IResult> ReceiveAsync(
        ProviderWebhook webhook,
        PaymentsDbContext db,
        OrderingClient ordering,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(webhook.Type, PaymentSucceeded, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(webhook.Reference))
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>(StringComparer.Ordinal) { ["webhook"] = [$"Only {PaymentSucceeded} webhooks with a reference are handled."] });
        }

        var payment = await ConfirmAsync(db, webhook.Reference, webhook.Id, cancellationToken);
        if (payment is null)
        {
            return Results.NotFound();
        }

        if (payment.Status != PaymentStatus.Confirmed)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: $"Payment {payment.Reference} was {payment.Status}, so it can't be confirmed.");
        }

        await ordering.RecordPaymentOutcomeAsync(payment.OrderId, PaymentOutcome.Confirmed, cancellationToken);
        return Results.Ok();
    }

    internal static async Task<Payment?> ConfirmAsync(
        PaymentsDbContext db,
        string reference,
        string? providerPaymentId,
        CancellationToken cancellationToken)
    {
        var payment = await db.Payments.SingleOrDefaultAsync(p => p.Reference == reference, cancellationToken);
        var attempt = 0;
        var saved = false;
        while (!saved && payment is not null && payment.Confirm(providerPaymentId))
        {
            attempt++;
            saved = await TrySaveElseReloadAsync(db, payment, attempt, cancellationToken);
        }

        return payment;
    }

    private static async Task<bool> TrySaveElseReloadAsync(PaymentsDbContext db, Payment payment, int attempt, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException) when (attempt < MaxConfirmAttempts)
        {
            await db.Entry(payment).ReloadAsync(cancellationToken);
            return false;
        }
    }

    internal sealed record ProviderWebhook(string? Type, string? Id, string? Reference);
}
