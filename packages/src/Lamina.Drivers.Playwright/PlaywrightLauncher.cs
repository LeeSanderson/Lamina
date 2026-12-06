using Microsoft.Playwright;

namespace Lamina.Drivers.Playwright;

internal sealed class PlaywrightLauncher : IBrowserLauncher, IAsyncDisposable
{
    private IPlaywright? _playwright;

    public async Task<IBrowser> LaunchAsync(BrowserTypeLaunchOptions options)
    {
        if (_playwright is null)
        {
            PinConsoleWriters();
            _playwright = await Microsoft.Playwright.Playwright.CreateAsync().ConfigureAwait(false);
        }

        return await _playwright.Chromium.LaunchAsync(options).ConfigureAwait(false);
    }

    public ValueTask DisposeAsync()
    {
        _playwright?.Dispose();
        return ValueTask.CompletedTask;
    }

    // Playwright.CreateAsync sets Console.InputEncoding and Console.OutputEncoding wherever Console.WindowHeight doesn't
    // throw, which includes Linux without a terminal. The OutputEncoding setter flushes and drops Console.Out and
    // Console.Error under the console's own lock, and deadlocks against any thread part-way through writing to
    // Console.Error, such as the console logger's; every thread that logs or writes to the console then waits forever.
    // Writers the application has set itself are left alone by that setter, so set the current ones back.
    private static void PinConsoleWriters()
    {
        Console.SetOut(Console.Out);
        Console.SetError(Console.Error);
    }
}
