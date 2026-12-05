using Microsoft.Playwright;

namespace Lamina.Drivers.Playwright;

internal interface IBrowserLauncher
{
    Task<IBrowser> LaunchAsync(BrowserTypeLaunchOptions options);
}
