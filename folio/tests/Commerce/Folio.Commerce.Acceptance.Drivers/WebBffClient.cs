using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Lamina.Drivers.Http;

namespace Folio.Commerce.Acceptance.Drivers;

// The Web BFF's API as its browser client uses it: through each signed-in user's own session cookie.
[SuppressMessage("Critical Code Smell", "S4018:Generic methods should provide type parameters", Justification = "Each reads the body as the type the caller states, like ReadFromJsonAsync<T>.")]
internal sealed partial class WebBffClient(SutHttpClients clients)
{
    private HttpClient Session(string user) => clients.Session(ApiDrivers.WebBff, user);

    // The code flow, headless: /login redirects to the issuer, whose form_post page a browser would submit at once.
    internal async Task SignInAsync(string user)
    {
        var http = Session(user);
        using var page = await http.GetAsync(new Uri("login?returnUrl=%2Fapi%2Fme", UriKind.Relative));
        var html = await page.Content.ReadAsStringAsync();
        var action = FormAction.Match(html);
        if (!page.IsSuccessStatusCode || !action.Success)
        {
            throw new InvalidOperationException($"Signing in as {user} didn't reach the identity provider's sign-in response ({page.StatusCode:D}): {html}");
        }

        var fields = HiddenField.Matches(html).ToDictionary(
            field => WebUtility.HtmlDecode(field.Groups["name"].Value),
            field => WebUtility.HtmlDecode(field.Groups["value"].Value),
            StringComparer.Ordinal);
        using var content = new FormUrlEncodedContent(fields);
        using var signedIn = await http.PostAsync(new Uri(WebUtility.HtmlDecode(action.Groups["action"].Value)), content);
        var me = await signedIn.ReadJsonAsync<Me>(CancellationToken.None);
        if (!string.Equals(me.Name, user, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Signed in as {user}, but the Web BFF says the user is {me.Name}.");
        }
    }

    internal async Task<T> GetAsync<T>(string user, string path)
    {
        using var response = await Session(user).GetAsync(new Uri(path, UriKind.Relative));
        return await response.ReadJsonAsync<T>(CancellationToken.None);
    }

    internal async Task<T> PostAsync<T>(string user, string path, object body)
    {
        using var response = await Session(user).PostAsJsonAsync(new Uri(path, UriKind.Relative), body);
        return await response.ReadJsonAsync<T>(CancellationToken.None);
    }

    // The caller reads the answer, including a refusal, and disposes of it.
    internal Task<HttpResponseMessage> PutAsync(string user, string path, object body) =>
        Session(user).PutAsJsonAsync(new Uri(path, UriKind.Relative), body);

    [GeneratedRegex("<form method=\"post\" action=\"(?<action>[^\"]+)\">", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex FormAction { get; }

    [GeneratedRegex("<input type=\"hidden\" name=\"(?<name>[^\"]+)\" value=\"(?<value>[^\"]*)\"\\s*/>", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex HiddenField { get; }

    private sealed record Me(string Name);
}
