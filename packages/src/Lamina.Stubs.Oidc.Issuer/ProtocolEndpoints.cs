using Microsoft.IdentityModel.Tokens;

namespace Lamina.Stubs.Oidc.Issuer;

internal static class ProtocolEndpoints
{
    internal const string AuthorizePath = "/authorize";
    internal const string TokenPath = "/token";
    internal const string JwksPath = "/jwks";
    internal const string EndSessionPath = "/end-session";
    internal const string FormPost = "form_post";
    internal const string S256 = "S256";

    private static readonly Dictionary<string, string[]> Capabilities = new(StringComparer.Ordinal)
    {
        ["response_types_supported"] = ["code"],
        ["response_modes_supported"] = [FormPost],
        ["grant_types_supported"] = ["authorization_code"],
        ["subject_types_supported"] = ["public"],
        ["id_token_signing_alg_values_supported"] = [SecurityAlgorithms.RsaSha256],
        ["code_challenge_methods_supported"] = [S256],
        ["token_endpoint_auth_methods_supported"] = ["client_secret_basic", "client_secret_post"],
        ["scopes_supported"] = ["openid", "profile", "email"],
        ["claims_supported"] = ["sub", "name", "email", "role"],
    };

    internal static void MapProtocolEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/.well-known/openid-configuration", Discovery);
        app.MapGet(JwksPath, (SigningKey key) => Results.Json(key.Jwks()));
        app.MapMethods(AuthorizePath, [HttpMethods.Get, HttpMethods.Post], AuthorizeEndpoint.HandleAsync);
        app.MapPost(TokenPath, TokenEndpoint.HandleAsync);
        app.MapMethods(EndSessionPath, [HttpMethods.Get, HttpMethods.Post], EndSessionEndpoint.HandleAsync);
    }

    // Tokens name the issuer the caller reached, so the browser and the relying party's back channel must use the same
    // address, as they do under Aspire and on a deployed SUT.
    internal static string IssuerOf(HttpRequest request) => $"{request.Scheme}://{request.Host}{request.PathBase}";

    private static IResult Discovery(HttpRequest request)
    {
        var issuer = IssuerOf(request);
        var document = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["issuer"] = issuer,
            ["authorization_endpoint"] = issuer + AuthorizePath,
            ["token_endpoint"] = issuer + TokenPath,
            ["jwks_uri"] = issuer + JwksPath,
            ["end_session_endpoint"] = issuer + EndSessionPath,
        };
        foreach (var (name, values) in Capabilities)
        {
            document[name] = values;
        }

        return Results.Json(document);
    }
}
