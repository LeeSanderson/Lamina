using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lamina.Drivers.Playwright;

/// <summary>
/// Registers the run's Chromium browser and each spec's <see cref="BrowserSessions"/>.
/// </summary>
public static class LaminaBuilderPlaywrightExtensions
{
    /// <summary>
    /// Registers one Chromium browser for the run, launched when a spec first opens a context, and a scoped
    /// <see cref="BrowserSessions"/> that drivers use to open a page per actor.
    /// </summary>
    public static LaminaBuilder AddPlaywright(this LaminaBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.TryAddSingleton<IBrowserLauncher, PlaywrightLauncher>();
        builder.Services.TryAddSingleton(sp => new PlaywrightBrowser(sp.GetRequiredService<IBrowserLauncher>(), sp.GetRequiredService<IConfiguration>()));
        builder.Services.TryAddScoped(sp => new BrowserSessions(
            sp.GetRequiredService<SpecScope>(),
            sp.GetRequiredService<ISystemUnderTest>(),
            sp.GetRequiredService<PlaywrightBrowser>(),
            sp.GetRequiredService<IConfiguration>()));
        return builder;
    }
}
