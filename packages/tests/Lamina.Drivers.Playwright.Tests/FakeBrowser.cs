namespace Lamina.Drivers.Playwright.Tests;

// Stands in for Chromium behind the launcher seam. Every context it creates is recorded, with its own page and tracing.
internal sealed class FakeBrowser : IBrowserLauncher
{
    public FakeBrowser()
    {
        Browser.NewContextAsync(Arg.Any<BrowserNewContextOptions>()).Returns(call =>
        {
            var context = Prepared.Count > 0 ? Prepared.Dequeue() : new FakeContext();
            context.Options = call.Arg<BrowserNewContextOptions>();
            Contexts.Add(context);
            return context.Context;
        });
    }

    public IBrowser Browser { get; } = Substitute.For<IBrowser>();

    public List<BrowserTypeLaunchOptions> Launches { get; } = [];

    public List<FakeContext> Contexts { get; } = [];

    public Exception? LaunchFailure { get; init; }

    // Contexts the test set up beforehand, handed out first, in order.
    public Queue<FakeContext> Prepared { get; } = new();

    public Task<IBrowser> LaunchAsync(BrowserTypeLaunchOptions options)
    {
        Launches.Add(options);
        return LaunchFailure is null ? Task.FromResult(Browser) : Task.FromException<IBrowser>(LaunchFailure);
    }
}

internal sealed class FakeContext
{
    public FakeContext()
    {
        Context.Tracing.Returns(Tracing);
        Context.NewPageAsync().Returns(Page);
        Context.Pages.Returns([Page]);
        Page.Context.Returns(Context);
        Page.Url.Returns("about:blank");
        Page.ScreenshotAsync(Arg.Any<PageScreenshotOptions>()).Returns([0x89, 0x50, 0x4E, 0x47]);
        Tracing.StopAsync(Arg.Any<TracingStopOptions>()).Returns(Task.CompletedTask).AndDoes(call =>
        {
            var path = call.Arg<TracingStopOptions?>()?.Path;
            if (path is not null)
            {
                File.WriteAllBytes(path, [0x50, 0x4B, 0x03, 0x04]);
            }
        });
    }

    public BrowserNewContextOptions Options { get; set; } = new();

    public IBrowserContext Context { get; } = Substitute.For<IBrowserContext>();

    public ITracing Tracing { get; } = Substitute.For<ITracing>();

    public IPage Page { get; } = Substitute.For<IPage>();
}
