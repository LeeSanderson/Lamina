namespace Folio.Catalogue;

// The publisher's push, handled synchronously and without authentication (signatures are out of scope, #59).
internal static partial class PublisherWebhook
{
    private const string PriceChanged = "price.changed";
    private const string Pounds = "GBP";

    internal static void MapPublisherWebhook(this IEndpointRouteBuilder app) =>
        app.MapPost("webhooks/publisher", ReceiveAsync);

    private static async Task<IResult> ReceiveAsync(
        PublisherEvent pushed,
        BookPrices prices,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(pushed.Type, PriceChanged, StringComparison.Ordinal))
        {
            return Results.NoContent();
        }

        if (!string.Equals(pushed.Currency, Pounds, StringComparison.Ordinal))
        {
            return Invalid("currency", $"Folio prices books in {Pounds} only.");
        }

        if (string.IsNullOrWhiteSpace(pushed.Isbn) || pushed.Price is not >= 0)
        {
            return Invalid("price", "A price change needs an ISBN and a price of zero or more.");
        }

        if (!await prices.ChangeByIsbnAsync(pushed.Isbn, pushed.Price.Value, cancellationToken))
        {
            LogUnknownIsbn(loggers.CreateLogger(typeof(PublisherWebhook)), pushed.Isbn);
        }

        return Results.NoContent();
    }

    private static IResult Invalid(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]>(StringComparer.Ordinal) { [field] = [message] });

    [LoggerMessage(Level = LogLevel.Information, Message = "The publisher changed the price of ISBN {Isbn}, which Folio doesn't stock; ignored.")]
    private static partial void LogUnknownIsbn(ILogger logger, string isbn);

    internal sealed record PublisherEvent(string? Type, string? Isbn, decimal? Price, string? Currency);
}
