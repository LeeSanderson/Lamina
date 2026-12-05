using System.Text;
using System.Text.Encodings.Web;

namespace Lamina.Stubs.Oidc.Issuer;

internal static class Pages
{
    private const string Html = "text/html; charset=utf-8";

    // The form_post response mode: a page that posts the response to the client's redirect URI as soon as it loads.
    // A headless client reads the form and posts it itself.
    internal static IResult FormPost(string target, IReadOnlyDictionary<string, string?> fields)
    {
        var html = new StringBuilder();
        html.Append("<!doctype html><html><head><title>Signing in</title></head><body onload=\"document.forms[0].submit()\">");
        html.Append("<form method=\"post\" action=\"").Append(HtmlEncoder.Default.Encode(target)).Append("\">");
        foreach (var (name, value) in fields.Where(field => field.Value is not null))
        {
            html.Append("<input type=\"hidden\" name=\"").Append(HtmlEncoder.Default.Encode(name))
                .Append("\" value=\"").Append(HtmlEncoder.Default.Encode(value!)).Append("\"/>");
        }

        html.Append("<noscript><button type=\"submit\">Continue</button></noscript></form></body></html>");
        return Results.Content(html.ToString(), Html);
    }

    internal static IResult Error(int status, string message) =>
        Results.Content(
            $"<!doctype html><html><head><title>Sign-in refused</title></head><body><h1>Sign-in refused</h1><p id=\"error\">{HtmlEncoder.Default.Encode(message)}</p></body></html>",
            Html,
            Encoding.UTF8,
            status);

    internal static IResult SignedOut() =>
        Results.Content("<!doctype html><html><head><title>Signed out</title></head><body><h1>Signed out</h1></body></html>", Html);
}
