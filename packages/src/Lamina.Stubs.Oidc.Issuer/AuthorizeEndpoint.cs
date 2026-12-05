namespace Lamina.Stubs.Oidc.Issuer;

// Approves at once when the request's baggage names a pre-arranged (test ID, user); there is no login page. Every refusal
// is an error page, never a redirect, so a mistake shows where it happened.
internal static class AuthorizeEndpoint
{
    private const string Endpoint = "authorize";
    private const string ScopeParameter = "scope";
    private const string ResponseTypeParameter = "response_type";
    private const string CodeChallengeParameter = "code_challenge";

    internal static async Task<IResult> HandleAsync(HttpRequest request, IssuerClients clients, SignIns signIns, AuthorizationCodes codes, Journal journal)
    {
        var parameters = await ProtocolRequest.ParametersAsync(request).ConfigureAwait(false);
        var (testId, user) = ProtocolRequest.Correlation(request);
        var clientId = parameters.GetValueOrDefault("client_id");

        IResult Refuse(int status, string message)
        {
            journal.Record(testId, Endpoint, clientId, user, "refused", message);
            return Pages.Error(status, message);
        }

        if (clients.Find(clientId) is not { } client)
        {
            return Refuse(StatusCodes.Status400BadRequest, $"client_id '{clientId}' isn't a registered client. Registered: {clients.Names}.");
        }

        var returnTo = parameters.GetValueOrDefault("redirect_uri");
        if (returnTo is null || !client.RedirectUris.Contains(returnTo, StringComparer.Ordinal))
        {
            return Refuse(
                StatusCodes.Status400BadRequest,
                $"redirect_uri '{returnTo}' isn't registered for client '{client.ClientId}'. Registered: {string.Join(", ", client.RedirectUris)}.");
        }

        if (RequestProblem(parameters) is { } problem)
        {
            return Refuse(StatusCodes.Status400BadRequest, problem);
        }

        if (testId is null || user is null)
        {
            var missing = testId is null ? ProtocolRequest.TestIdKey : ProtocolRequest.UserKey;
            return Refuse(
                StatusCodes.Status403Forbidden,
                $"The sign-in request carries no {missing} baggage, so no pre-arranged sign-in can match it. " +
                $"Send it from a session that carries {ProtocolRequest.TestIdKey}=<test ID>,{ProtocolRequest.UserKey}=<alias>.");
        }

        if (signIns.Find(testId, user) is not { } signIn)
        {
            return Refuse(
                StatusCodes.Status403Forbidden,
                $"No sign-in is arranged for user '{user}' in test {testId}. Arrange it with WillSignIn before signing in.");
        }

        var code = codes.Issue(new Grant(
            testId,
            user,
            client.ClientId,
            returnTo,
            parameters[CodeChallengeParameter]!,
            parameters.GetValueOrDefault("nonce"),
            parameters[ScopeParameter]!,
            signIn));
        journal.Record(testId, Endpoint, client.ClientId, user, "approved", detail: null);
        return Pages.FormPost(returnTo, new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["code"] = code,
            ["state"] = parameters.GetValueOrDefault("state"),
            ["iss"] = ProtocolEndpoints.IssuerOf(request),
        });
    }

    private static string? RequestProblem(IReadOnlyDictionary<string, string?> parameters)
    {
        var scope = parameters.GetValueOrDefault(ScopeParameter);
        var responseType = parameters.GetValueOrDefault(ResponseTypeParameter);
        var responseMode = parameters.GetValueOrDefault("response_mode");
        if (!string.Equals(responseType, "code", StringComparison.Ordinal))
        {
            return $"response_type '{responseType}' isn't supported. Only 'code' is.";
        }

        if (!(scope ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("openid", StringComparer.Ordinal))
        {
            return $"scope '{scope}' doesn't include 'openid'.";
        }

        if (!string.Equals(responseMode, ProtocolEndpoints.FormPost, StringComparison.Ordinal))
        {
            return $"response_mode '{responseMode}' isn't supported. Only '{ProtocolEndpoints.FormPost}' is.";
        }

        var hasS256Challenge = !string.IsNullOrEmpty(parameters.GetValueOrDefault(CodeChallengeParameter)) &&
            string.Equals(parameters.GetValueOrDefault("code_challenge_method"), ProtocolEndpoints.S256, StringComparison.Ordinal);
        return hasS256Challenge
            ? null
            : $"The request has no {ProtocolEndpoints.S256} PKCE code_challenge. Send code_challenge and code_challenge_method={ProtocolEndpoints.S256}.";
    }
}
