using System.Globalization;

namespace Folio.Web;

// Text written for people. The BFF sends domain values; the web driver maps this text back to them.
internal static class Shown
{
    private static readonly CultureInfo Pounds = CultureInfo.GetCultureInfo("en-GB");

    internal static string Price(decimal amount) => amount.ToString("C", Pounds);

    internal static string OrderStatus(string status) =>
        string.Equals(status, "Pending", StringComparison.Ordinal) ? "Awaiting payment" : status;

    internal static string RejectionReason(string reason) => reason switch
    {
        "PaymentDeclined" => "Payment declined",
        "PaymentFailed" => "Payment failed",
        _ => reason,
    };
}
