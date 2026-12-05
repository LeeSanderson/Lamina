namespace Folio.Commerce.Acceptance.Drivers.Web;

// The web app shows text written for people; specs assert domain values. This is the one table between the two.
internal static class ShownText
{
    private static readonly Dictionary<string, string> Statuses = new(StringComparer.Ordinal)
    {
        ["Awaiting payment"] = "Pending",
        ["Confirmed"] = "Confirmed",
        ["Rejected"] = "Rejected",
    };

    private static readonly Dictionary<string, string> Reasons = new(StringComparer.Ordinal)
    {
        ["Payment declined"] = "PaymentDeclined",
        ["Payment failed"] = "PaymentFailed",
    };

    internal static string Status(string? shown) => Lookup(Statuses, shown, "order status");

    internal static string Reason(string? shown) => Lookup(Reasons, shown, "rejection reason");

    private static string Lookup(Dictionary<string, string> table, string? shown, string what)
    {
        var text = shown?.Trim() ?? "";
        return table.TryGetValue(text, out var value)
            ? value
            : throw new InvalidOperationException($"The web app shows the {what} '{text}', which the web driver doesn't know.");
    }
}
