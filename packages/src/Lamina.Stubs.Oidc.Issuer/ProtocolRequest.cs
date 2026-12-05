using System.Diagnostics;

namespace Lamina.Stubs.Oidc.Issuer;

// What the protocol endpoints read from a request: its parameters, from the query or a form, and the Lamina baggage.
internal static class ProtocolRequest
{
    internal const string TestIdKey = "lamina.test";
    internal const string UserKey = "lamina.user";

    private static readonly DistributedContextPropagator W3C = DistributedContextPropagator.CreateW3CPropagator();

    internal static async Task<IReadOnlyDictionary<string, string?>> ParametersAsync(HttpRequest request)
    {
        var parameters = request.Query.ToDictionary<KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues>, string, string?>(
            pair => pair.Key,
            pair => pair.Value.ToString(),
            StringComparer.Ordinal);
        if (HttpMethods.IsPost(request.Method) && request.HasFormContentType)
        {
            foreach (var (name, value) in await request.ReadFormAsync().ConfigureAwait(false))
            {
                parameters[name] = value.ToString();
            }
        }

        return parameters;
    }

    internal static (string? TestId, string? User) Correlation(HttpRequest request)
    {
        var header = string.Join(',', request.Headers["baggage"].Where(value => !string.IsNullOrWhiteSpace(value)));
        if (header.Length == 0)
        {
            return (null, null);
        }

        var baggage = W3C.ExtractBaggage(header, GetHeader)?.ToList() ?? [];
        string? Value(string key) => baggage.Find(entry => string.Equals(entry.Key, key, StringComparison.Ordinal)).Value;
        return (Value(TestIdKey), Value(UserKey));
    }

    private static void GetHeader(object? carrier, string fieldName, out string? fieldValue, out IEnumerable<string>? fieldValues)
    {
        fieldValues = null;
        fieldValue = string.Equals(fieldName, "baggage", StringComparison.OrdinalIgnoreCase) ? carrier as string : null;
    }
}
