using System.Diagnostics.CodeAnalysis;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Lamina.Stubs.Oidc.Issuer;

// The issuer keeps no session, so signing out only checks where to send the user back to.
internal static class EndSessionEndpoint
{
    private const string PostLogoutParameter = "post_logout_redirect_uri";

    internal static async Task<IResult> HandleAsync(HttpRequest request, IssuerClients clients, SigningKey key)
    {
        var parameters = await ProtocolRequest.ParametersAsync(request).ConfigureAwait(false);
        var hint = parameters.GetValueOrDefault("id_token_hint");
        var returnTo = parameters.GetValueOrDefault(PostLogoutParameter);
        if (hint is null)
        {
            return returnTo is null
                ? Pages.SignedOut()
                : Pages.Error(StatusCodes.Status400BadRequest, $"{PostLogoutParameter} '{returnTo}' needs an id_token_hint to check it against.");
        }

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(hint, HintValidation(ProtocolEndpoints.IssuerOf(request), clients, key)).ConfigureAwait(false);
        if (!validation.IsValid || validation.SecurityToken is not JsonWebToken idToken)
        {
            return Pages.Error(StatusCodes.Status400BadRequest, $"The id_token_hint isn't a token this issuer signed for a registered client: {validation.Exception?.Message}");
        }

        if (returnTo is null)
        {
            return Pages.SignedOut();
        }

        var client = clients.Find(idToken.Audiences.FirstOrDefault())!;
        if (!client.PostLogoutRedirectUris.Contains(returnTo, StringComparer.Ordinal))
        {
            return Pages.Error(
                StatusCodes.Status400BadRequest,
                $"{PostLogoutParameter} '{returnTo}' isn't registered for client '{client.ClientId}'. " +
                $"Registered: {(client.PostLogoutRedirectUris.Count == 0 ? "none" : string.Join(", ", client.PostLogoutRedirectUris))}.");
        }

        return Results.Redirect(WithState(returnTo, parameters.GetValueOrDefault("state")));
    }

    // OIDC RP-Initiated Logout §2: the hint may have expired, and it still identifies the client.
    [SuppressMessage("Security", "CA5404:Do not disable token validation checks", Justification = "An expired id_token_hint is still a valid hint (OIDC RP-Initiated Logout 1.0 §2).")]
    private static TokenValidationParameters HintValidation(string issuer, IssuerClients clients, SigningKey key) => new()
    {
        ValidIssuer = issuer,
        ValidAudiences = clients.Ids,
        ValidateLifetime = false,
        IssuerSigningKey = key.Key,
    };

    private static string WithState(string returnTo, string? state)
    {
        if (state is null)
        {
            return returnTo;
        }

        var separator = returnTo.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        return $"{returnTo}{separator}state={Uri.EscapeDataString(state)}";
    }
}
