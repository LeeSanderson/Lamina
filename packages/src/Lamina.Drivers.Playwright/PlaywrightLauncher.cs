using Microsoft.Playwright;

namespace Lamina.Drivers.Playwright;

internal sealed class PlaywrightLauncher : IBrowserLauncher, IAsyncDisposable
{
    private IPlaywright? _playwright;

    public async Task<IBrowser> LaunchAsync(BrowserTypeLaunchOptions options)
    {
        if (_playwright is null)
        {
            PinConsoleWritersAgainstPlaywrightsEncodingReset();
            _playwright = await Microsoft.Playwright.Playwright.CreateAsync().ConfigureAwait(false);
        }

        return await _playwright.Chromium.LaunchAsync(options).ConfigureAwait(false);
    }

    public ValueTask DisposeAsync()
    {
        _playwright?.Dispose();
        return ValueTask.CompletedTask;
    }

    private static void PinConsoleWritersAgainstPlaywrightsEncodingReset()
    {
        Console.SetOut(Console.Out);
        Console.SetError(Console.Error);
    }
}
