using System.IO.Compression;

namespace Lamina.Playwright.IntegrationTests;

[Collection(typeof(BrowserCollection))]
public sealed class EvidenceTests
{
    [Fact]
    public async Task AFailingSpecGetsEachActorsTraceScreenshotAndPageUrl()
    {
        var (run, _) = await PlaywrightSuite.StartAsync();
        await using var __ = run;
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var sessions = scope.Services.GetRequiredService<BrowserSessions>();
        await (await sessions.OpenAsync("web", "alice")).GotoAsync("orders/7");
        var sink = new RecordingSink();

        await scope.CollectEvidenceAsync(sink);

        TraceEntries(sink.Files["trace-alice.zip"]).ShouldContain(entry => entry.EndsWith(".trace", StringComparison.Ordinal));
        sink.Files["screenshot-alice.png"].Take(4).ShouldBe([0x89, 0x50, 0x4E, 0x47]);
        sink.Texts["url-alice"].ShouldEndWith("/orders/7");
        scope.Summary.ShouldEndWith(" · page: /orders/7");
    }

    // Playwright records each context's trace in a playwright-artifacts-* temp folder made per browser launch, and deletes the
    // folder when the browser closes. Only a failing spec's evidence collection saves a trace out of it.
    [Fact]
    public async Task APassingSpecKeepsNoTrace()
    {
        var before = ArtifactFolders();
        var (run, _) = await PlaywrightSuite.StartAsync();
        List<string> artifacts;
        await using (run)
        {
            await using var scope = run.CreateScope(channel: null, specName: "spec");
            var page = await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web", "alice");
            await page.GotoAsync("orders/7");
            artifacts = [.. ArtifactFolders().Except(before, StringComparer.Ordinal)];
        }

        artifacts.ShouldNotBeEmpty();
        artifacts.ShouldAllBe(folder => !Directory.Exists(folder));
        Directory.GetFiles(Path.GetTempPath(), "lamina-trace-*").ShouldBeEmpty();
    }
    private static string[] ArtifactFolders() => Directory.GetDirectories(Path.GetTempPath(), "playwright-artifacts-*");

    private static string[] TraceEntries(byte[] zip)
    {
        using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        return [.. archive.Entries.Select(entry => entry.FullName)];
    }

    private sealed class RecordingSink : IEvidenceSink
    {
        public Dictionary<string, byte[]> Files { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, string> Texts { get; } = new(StringComparer.Ordinal);

        public void AddFile(string name, byte[] bytes, string contentType) => Files.Add(name, bytes);

        public void AddText(string name, string value) => Texts.Add(name, value);
    }
}
