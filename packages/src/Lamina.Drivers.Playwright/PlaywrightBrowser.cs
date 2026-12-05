using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;

namespace Lamina.Drivers.Playwright;

// The run's one browser, launched the first time a spec opens a context, so a run of only api specs never starts it.
internal sealed class PlaywrightBrowser : IAsyncDisposable
{
    private const string HeadlessKey = "Lamina:Playwright:Headless";

    private readonly Lazy<Task<IBrowser>> _browser;

    internal PlaywrightBrowser(IBrowserLauncher launcher, IConfiguration configuration)
    {
        var options = new BrowserTypeLaunchOptions { Headless = Headless(configuration) };
        _browser = new Lazy<Task<IBrowser>>(() => LaunchAsync(launcher, options));
    }

    internal Task<IBrowser> GetAsync() => _browser.Value;

    public async ValueTask DisposeAsync()
    {
        if (_browser.IsValueCreated && _browser.Value.IsCompletedSuccessfully)
        {
            await (await _browser.Value.ConfigureAwait(false)).DisposeAsync().ConfigureAwait(false);
        }
    }

    private static async Task<IBrowser> LaunchAsync(IBrowserLauncher launcher, BrowserTypeLaunchOptions options)
    {
        try
        {
            return await launcher.LaunchAsync(options).ConfigureAwait(false);
        }
        catch (PlaywrightException error) when (IsMissingBrowser(error))
        {
            var script = Path.Combine(AppContext.BaseDirectory, "playwright.ps1");
            throw new InvalidOperationException($"Playwright's Chromium isn't installed. Install it with: pwsh {script} install chromium", error);
        }
    }

    private static bool IsMissingBrowser(PlaywrightException error) =>
        error.Message.Contains("Executable doesn't exist", StringComparison.Ordinal);

    private static bool Headless(IConfiguration configuration)
    {
        var configured = configuration[HeadlessKey];
        if (string.IsNullOrWhiteSpace(configured))
        {
            return true;
        }

        return bool.TryParse(configured, out var headless)
            ? headless
            : throw new InvalidOperationException($"{HeadlessKey} is '{configured}', but it must be true or false.");
    }
}
