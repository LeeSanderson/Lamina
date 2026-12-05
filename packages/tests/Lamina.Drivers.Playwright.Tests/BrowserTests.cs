namespace Lamina.Drivers.Playwright.Tests;

public sealed class BrowserTests
{
    [Fact]
    public async Task TheBrowserLaunchesOnTheFirstContextAndOnlyOncePerRun()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var first = run.CreateScope(channel: null, specName: "first");
        await using var second = run.CreateScope(channel: null, specName: "second");
        var firstSessions = first.Services.GetRequiredService<BrowserSessions>();

        browser.Launches.ShouldBeEmpty();

        await firstSessions.OpenAsync("web-bff", "alice");
        await second.Services.GetRequiredService<BrowserSessions>().OpenAsync("web-bff", "bob");

        browser.Launches.Count.ShouldBe(1);
    }

    [Fact]
    public async Task AMissingBrowserFailsWithTheCommandThatInstallsIt()
    {
        var browser = new FakeBrowser
        {
            LaunchFailure = new PlaywrightException("Executable doesn't exist at /home/runner/.cache/ms-playwright/chromium_headless_shell-1200/chrome-linux/headless_shell"),
        };
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web-bff", "alice"));

        failure.Message.ShouldBe(
            $"Playwright's Chromium isn't installed. Install it with: pwsh {Path.Combine(AppContext.BaseDirectory, "playwright.ps1")} install chromium");
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("false", false)]
    public async Task TheBrowserIsHeadlessUnlessConfiguredOtherwise(string? headless, bool expected)
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser, lamina => lamina.Configuration["Lamina:Playwright:Headless"] = headless);
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web-bff", "alice");

        browser.Launches.ShouldHaveSingleItem().Headless.ShouldBe(expected);
    }
}
