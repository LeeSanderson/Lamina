using Lamina.Drivers.Playwright;
using Microsoft.Playwright;

namespace Folio.Commerce.Acceptance.Drivers.Web;

// Each user's page in the web app, and who the spec's web drivers act as: the user who signed in last.
internal sealed class WebSessions(BrowserSessions browser)
{
    private readonly Dictionary<string, IPage> _pages = new(StringComparer.Ordinal);
    private IPage? _current;

    internal IPage Page => _current ?? throw new InvalidOperationException(
        "No one is signed in to the web app. Sign in as a customer or staff member before acting.");

    // The real sign-in flow, as a user clicks through it: the identity provider must already expect the user.
    internal async Task SignInAsync(string user)
    {
        if (!_pages.TryGetValue(user, out var page))
        {
            page = await browser.OpenAsync(WebDrivers.WebBff, user);
            await page.GotoAsync("./");
            await page.GetByTestId("header-sign-in").ClickAsync();
            var signedInAs = await page.GetByTestId("header-user").TextContentAsync();
            if (!string.Equals(signedInAs?.Trim(), user, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Signed in as {user}, but the web app's header says {signedInAs}.");
            }

            _pages[user] = page;
        }

        _current = page;
    }
}
