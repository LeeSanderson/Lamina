using System.Diagnostics;

namespace Lamina;

/// <summary>
/// The W3C baggage that carries a spec's test ID through the system, and the one parser for it on the test side. The format
/// allows optional whitespace around <c>=</c> and <c>,</c>, and real propagators write both spellings, so baggage is always
/// parsed, never compared as a string.
/// </summary>
public static class LaminaBaggage
{
    /// <summary>
    /// The baggage key whose value is the spec's test ID.
    /// </summary>
    public static string TestIdKey => "lamina.test";

    /// <summary>
    /// The baggage key whose value is the aliased user a session acts as, which a pre-arranged sign-in keys on.
    /// </summary>
    public static string UserKey => "lamina.user";

    private const string HeaderName = "baggage";

    private static readonly DistributedContextPropagator W3C = DistributedContextPropagator.CreateW3CPropagator();

    /// <summary>
    /// Parses the values of one or more <c>baggage</c> headers, joined with <c>,</c> as repeated headers are, into their entries
    /// with keys and values percent-decoded. A malformed member is skipped.
    /// </summary>
    public static IReadOnlyList<KeyValuePair<string, string?>> Parse(params IEnumerable<string?> headers)
    {
        var joined = string.Join(',', headers.Where(header => !string.IsNullOrWhiteSpace(header)));
        if (joined.Length == 0)
        {
            return [];
        }

        return [.. W3C.ExtractBaggage(joined, GetHeader) ?? []];
    }

    /// <summary>
    /// Gets the test ID from the values of one or more <c>baggage</c> headers, or <see langword="null"/> when there's no
    /// <see cref="TestIdKey"/> entry.
    /// </summary>
    public static string? TestId(params IEnumerable<string?> headers) =>
        Parse(headers).FirstOrDefault(entry => string.Equals(entry.Key, TestIdKey, StringComparison.Ordinal)).Value;

    private static void GetHeader(object? carrier, string fieldName, out string? fieldValue, out IEnumerable<string>? fieldValues)
    {
        fieldValues = null;
        fieldValue = string.Equals(fieldName, HeaderName, StringComparison.OrdinalIgnoreCase) && carrier is string header ? header : null;
    }
}
