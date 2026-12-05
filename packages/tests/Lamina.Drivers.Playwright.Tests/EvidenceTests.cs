namespace Lamina.Drivers.Playwright.Tests;

public sealed class EvidenceTests
{
    [Fact]
    public async Task ASpecThatOpensNoSessionCollectsNoBrowserEvidenceAndLaunchesNoBrowser()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        _ = scope.Services.GetRequiredService<BrowserSessions>();
        var sink = new RecordingSink();

        await scope.CollectEvidenceAsync(sink);

        sink.Files.ShouldBeEmpty();
        sink.Texts.ShouldBeEmpty();
        browser.Launches.ShouldBeEmpty();
    }

    [Fact]
    public async Task EachContextAttachesItsTraceScreenshotAndPageUrl()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var sessions = scope.Services.GetRequiredService<BrowserSessions>();
        (await sessions.OpenAsync("web-bff", "alice")).Url.Returns("http://web-bff.test:8080/books/dune");
        (await sessions.OpenAsync("web-bff", "bob")).Url.Returns("http://web-bff.test:8080/staff/books/dune");
        var sink = new RecordingSink();

        await scope.CollectEvidenceAsync(sink);

        sink.Files.Keys.ShouldBe(["trace-alice.zip", "screenshot-alice.png", "trace-bob.zip", "screenshot-bob.png"], ignoreOrder: true);
        sink.Files["trace-alice.zip"].Bytes.ShouldBe([0x50, 0x4B, 0x03, 0x04]);
        sink.Files["trace-alice.zip"].ContentType.ShouldBe("application/zip");
        sink.Files["screenshot-bob.png"].Bytes.ShouldBe([0x89, 0x50, 0x4E, 0x47]);
        sink.Files["screenshot-bob.png"].ContentType.ShouldBe("image/png");
        sink.Texts.ShouldBe(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["url-alice"] = "http://web-bff.test:8080/books/dune",
            ["url-bob"] = "http://web-bff.test:8080/staff/books/dune",
        });
    }

    [Fact]
    public async Task TheFooterShowsTheCurrentActorsPage()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var sessions = scope.Services.GetRequiredService<BrowserSessions>();
        (await sessions.OpenAsync("web-bff", "alice")).Url.Returns("http://web-bff.test:8080/books/dune");
        (await sessions.OpenAsync("web-bff", "bob")).Url.Returns("http://web-bff.test:8080/orders/7?tab=lines");

        await scope.CollectEvidenceAsync(new RecordingSink());

        scope.Summary.ShouldBe($"Test {scope.TestId} on 'web' · aliases: none · page: /orders/7?tab=lines");
    }

    [Fact]
    public async Task APageThatHasNotNavigatedShowsItsRawUrlInTheFooter()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web-bff", "alice");

        await scope.CollectEvidenceAsync(new RecordingSink());

        scope.Summary.ShouldEndWith(" · page: about:blank");
    }

    private sealed class RecordingSink : IEvidenceSink
    {
        public Dictionary<string, (byte[] Bytes, string ContentType)> Files { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, string> Texts { get; } = new(StringComparer.Ordinal);

        public void AddFile(string name, byte[] bytes, string contentType) => Files.Add(name, (bytes, contentType));

        public void AddText(string name, string value) => Texts.Add(name, value);
    }
}
