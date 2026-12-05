using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Lamina.Stubs.Oidc.Issuer;

// The authorization_code grant only: no refresh, no other grants.
internal static class TokenEndpoint
{
    private const string Endpoint = "token";
    private const string InvalidClient = "invalid_client";
    private const string InvalidGrant = "invalid_grant";
    private const string BasicScheme = "Basic ";

    internal static async Task<IResult> HandleAsync(HttpRequest request, IssuerClients clients, AuthorizationCodes codes, Journal journal, Tokens tokens)
    {
        if (!request.HasFormContentType)
        {
            return Error(StatusCodes.Status400BadRequest, "invalid_request", "The token request must be an application/x-www-form-urlencoded POST.");
        }

        var form = await request.ReadFormAsync().ConfigureAwait(false);
        var (clientId, clientSecret) = ClientCredentials(request, form);
        var (testId, user) = ProtocolRequest.Correlation(request);

        IResult Refuse(int status, string error, string message)
        {
            journal.Record(testId, Endpoint, clientId, user, "refused", message);
            return Error(status, error, message);
        }

        if (clients.Find(clientId) is not { } client)
        {
            return Refuse(StatusCodes.Status401Unauthorized, InvalidClient, $"client_id '{clientId}' isn't a registered client. Registered: {clients.Names}.");
        }

        if (!SecretsMatch(client.ClientSecret, clientSecret))
        {
            return Refuse(StatusCodes.Status401Unauthorized, InvalidClient, $"The client_secret for client '{client.ClientId}' doesn't match the configured one.");
        }

        if (!string.Equals(form["grant_type"], "authorization_code", StringComparison.Ordinal))
        {
            return Refuse(
                StatusCodes.Status400BadRequest,
                "unsupported_grant_type",
                $"grant_type '{form["grant_type"]}' isn't supported. Only 'authorization_code' is: the issuer offers no refresh.");
        }

        if (codes.Redeem(form["code"].ToString()) is not { } grant)
        {
            return Refuse(StatusCodes.Status400BadRequest, InvalidGrant, "The code is unknown, expired or already redeemed.");
        }

        (testId, user) = (grant.TestId, grant.User);
        if (GrantProblem(grant, client, form) is { } problem)
        {
            return Refuse(StatusCodes.Status400BadRequest, InvalidGrant, problem);
        }

        journal.Record(testId, Endpoint, client.ClientId, user, "issued", detail: null);
        return Results.Json(tokens.For(grant, ProtocolEndpoints.IssuerOf(request)));
    }

    private static string? GrantProblem(Grant grant, IssuerClient client, IFormCollection form)
    {
        if (!string.Equals(grant.ClientId, client.ClientId, StringComparison.Ordinal))
        {
            return $"The code was issued to client '{grant.ClientId}', not '{client.ClientId}'.";
        }

        if (!string.Equals(form["redirect_uri"], grant.ReturnTo, StringComparison.Ordinal))
        {
            return $"redirect_uri '{form["redirect_uri"]}' doesn't match '{grant.ReturnTo}', the one the code was issued for.";
        }

        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"].ToString())));
        return string.Equals(challenge, grant.CodeChallenge, StringComparison.Ordinal)
            ? null
            : "The code_verifier doesn't match the code_challenge sent to /authorize.";
    }

    private static (string? ClientId, string? ClientSecret) ClientCredentials(HttpRequest request, IFormCollection form)
    {
        var authorization = request.Headers.Authorization.ToString();
        if (authorization.StartsWith(BasicScheme, StringComparison.OrdinalIgnoreCase))
        {
            return BasicCredentials(authorization[BasicScheme.Length..].Trim());
        }

        var clientId = form["client_id"].ToString();
        return (clientId.Length > 0 ? clientId : null, form["client_secret"]);
    }

    // RFC 6749 §2.3.1: the ID and secret are form-encoded before they're joined and base64-encoded.
    private static (string? ClientId, string? ClientSecret) BasicCredentials(string encoded)
    {
        try
        {
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
            var colon = decoded.IndexOf(':', StringComparison.Ordinal);
            return colon > 0
                ? (Uri.UnescapeDataString(decoded[..colon].Replace('+', ' ')), Uri.UnescapeDataString(decoded[(colon + 1)..].Replace('+', ' ')))
                : (null, null);
        }
        catch (FormatException)
        {
            return (null, null);
        }
    }

    private static bool SecretsMatch(string expected, string? actual) =>
        actual is not null && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
            SHA256.HashData(Encoding.UTF8.GetBytes(actual)));

    private static IResult Error(int status, string code, string description) =>
        Results.Json(new Dictionary<string, string>(StringComparer.Ordinal) { ["error"] = code, ["error_description"] = description }, statusCode: status);
}
