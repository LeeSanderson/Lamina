using System.Net;
using System.Text.RegularExpressions;

namespace Lamina.Stubs.Oidc.Tests;

// What a browser does with the issuer's form_post page, done by hand: read the form and post it to the relying party.
internal static partial class Headless
{
    internal static async Task<HttpResponseMessage> SignInAsync(HttpClient session)
    {
        var page = await session.GetAsync(new Uri("login", UriKind.Relative), TestContext.Current.CancellationToken);
        return await SubmitFormPostAsync(session, page);
    }

    internal static async Task<HttpResponseMessage> SubmitFormPostAsync(HttpClient session, HttpResponseMessage page)
    {
        var html = await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        if (FormPost(html) is not { } form)
        {
            return page;
        }

        page.Dispose();
        using var content = new FormUrlEncodedContent(form.Fields);
        return await session.PostAsync(form.Action, content, TestContext.Current.CancellationToken);
    }

    internal static (Uri Action, Dictionary<string, string> Fields)? FormPost(string html)
    {
        var action = FormAction.Match(html);
        if (!action.Success)
        {
            return null;
        }

        var fields = HiddenField.Matches(html).ToDictionary(
            field => WebUtility.HtmlDecode(field.Groups["name"].Value),
            field => WebUtility.HtmlDecode(field.Groups["value"].Value),
            StringComparer.Ordinal);
        return (new Uri(WebUtility.HtmlDecode(action.Groups["action"].Value)), fields);
    }

    [GeneratedRegex("<form method=\"post\" action=\"(?<action>[^\"]+)\">", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex FormAction { get; }

    [GeneratedRegex("<input type=\"hidden\" name=\"(?<name>[^\"]+)\" value=\"(?<value>[^\"]*)\"\\s*/>", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex HiddenField { get; }
}
