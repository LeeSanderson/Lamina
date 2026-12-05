using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;

namespace Lamina.Stubs.Oidc.Tests;

// The issuer's protocol endpoints spoken by hand, to get the requests a real relying party never sends wrong.
internal sealed class RawProtocol(SignInWorld world) : IDisposable
{
    internal const string Verifier = "a-code-verifier-that-is-long-enough-for-pkce-0123456789";

    private readonly HttpClient _http = new(new SocketsHttpHandler { AllowAutoRedirect = false });

    internal static string Challenge(string verifier) => WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    internal Dictionary<string, string> AuthorizeParameters() => new(StringComparer.Ordinal)
    {
        ["client_id"] = SignInWorld.ClientId,
        ["redirect_uri"] = world.RedirectUri.ToString(),
        ["response_type"] = "code",
        ["response_mode"] = "form_post",
        ["scope"] = "openid email",
        ["state"] = "the-state",
        ["nonce"] = "the-nonce",
        ["code_challenge"] = Challenge(Verifier),
        ["code_challenge_method"] = "S256",
    };

    internal async Task<HttpResponseMessage> AuthorizeAsync(IReadOnlyDictionary<string, string> parameters, string? baggage)
    {
        var uri = QueryHelpers.AddQueryString(new Uri(world.Identity, "authorize").ToString(), parameters.Select(p => new KeyValuePair<string, string?>(p.Key, p.Value)));
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(uri));
        if (baggage is not null)
        {
            request.Headers.Add("baggage", baggage);
        }

        return await _http.SendAsync(request, TestContext.Current.CancellationToken);
    }

    internal async Task<string> CodeAsync(string testId, string user)
    {
        using var approved = await AuthorizeAsync(AuthorizeParameters(), $"lamina.test={testId},lamina.user={user}");
        var form = Headless.FormPost(await approved.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            ?? throw new InvalidOperationException($"/authorize didn't approve: {approved.StatusCode}");
        return form.Fields["code"];
    }

    internal Dictionary<string, string> TokenForm(string code) => new(StringComparer.Ordinal)
    {
        ["grant_type"] = "authorization_code",
        ["code"] = code,
        ["redirect_uri"] = world.RedirectUri.ToString(),
        ["code_verifier"] = Verifier,
    };

    internal async Task<(System.Net.HttpStatusCode Status, JsonObject Body)> TokenAsync(IReadOnlyDictionary<string, string> form, string clientSecret)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(world.Identity, "token"))
        {
            Content = new FormUrlEncodedContent(form),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{SignInWorld.ClientId}:{clientSecret}")));
        using var response = await _http.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        return (response.StatusCode, body.ShouldNotBeNull());
    }

    internal async Task<HttpResponseMessage> EndSessionAsync(string idToken, Uri postLogoutRedirectUri)
    {
        var uri = QueryHelpers.AddQueryString(new Uri(world.Identity, "end-session").ToString(), new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["id_token_hint"] = idToken,
            ["post_logout_redirect_uri"] = postLogoutRedirectUri.ToString(),
            ["state"] = "the-state",
        });
        return await _http.GetAsync(new Uri(uri), TestContext.Current.CancellationToken);
    }

    public void Dispose() => _http.Dispose();
}
