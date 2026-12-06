using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;

namespace Lamina.Drivers.Playwright;

/// <summary>
/// A spec's browser sessions: one Playwright context per signed-in actor, all open until the spec scope ends. The latest
/// session opened is the current actor.
/// </summary>
public sealed class BrowserSessions : IFailureEvidence, IAsyncDisposable
{
    private static readonly TimeSpan PlaywrightDefaultTimeout = TimeSpan.FromSeconds(30);

    private readonly SpecScope _scope;
    private readonly ISystemUnderTest _sut;
    private readonly PlaywrightBrowser _browser;
    private readonly float _timeoutMs;
    private readonly List<Session> _sessions = [];

    internal BrowserSessions(SpecScope scope, ISystemUnderTest sut, PlaywrightBrowser browser, IConfiguration configuration)
    {
        _scope = scope;
        _sut = sut;
        _browser = browser;
        _timeoutMs = float.CreateSaturating(PlaywrightDefaultTimeout.TotalMilliseconds * TimeoutMultiplier.Read(configuration));
    }

    /// <summary>
    /// Opens a browser context for <paramref name="user"/>, an actor's alias such as <c>alice</c>, and returns its page. The
    /// context's base URL is the SUT endpoint <paramref name="endpoint"/>, every request carries the baggage
    /// <c>lamina.test=&lt;test id&gt;,lamina.user=&lt;user&gt;</c>, the endpoint's origin has a <c>lamina-test</c> cookie,
    /// tracing is on, and Playwright's default timeouts are scaled by <c>Lamina:TimeoutMultiplier</c>. If the spec fails, the
    /// context's trace, a screenshot and its page URL are attached as failure evidence.
    /// </summary>
    public async Task<IPage> OpenAsync(string endpoint, string user)
    {
        ArgumentException.ThrowIfNullOrEmpty(endpoint);
        ArgumentException.ThrowIfNullOrEmpty(user);
        if (_sessions.Exists(session => string.Equals(session.User, user, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException($"'{user}' already has a browser session in this spec. Use the page OpenAsync returned for them.");
        }

        var baseUrl = _sut.Endpoint(endpoint);
        var browser = await _browser.GetAsync().ConfigureAwait(false);
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = baseUrl.ToString(),
            ExtraHTTPHeaders = new Dictionary<string, string>(StringComparer.Ordinal) { ["baggage"] = Baggage(user) },
        }).ConfigureAwait(false);
        IPage page;
        try
        {
            page = await SetUpAsync(context, baseUrl).ConfigureAwait(false);
        }
        catch
        {
            await context.CloseAsync().ConfigureAwait(false);
            throw;
        }

        _sessions.Add(new Session(user, context, page));
        if (_sessions.Count == 1)
        {
            _scope.Enlist(this);
        }

        return page;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var session in _sessions)
        {
            await session.Context.CloseAsync().ConfigureAwait(false);
        }
    }

    async Task IFailureEvidence.CollectAsync(IEvidenceSink sink)
    {
        if (_sessions.Count == 0)
        {
            return;
        }

        _scope.AddFooterNote($"page: {PageOf(_sessions[^1])}");
        foreach (var session in _sessions)
        {
            await CollectEachAsync(
                ($"url-{session.User}", () => AddTextAsync(sink, $"url-{session.User}", session.Page.Url)),
                ($"screenshot-{session.User}.png", async () => sink.AddFile($"screenshot-{session.User}.png", await session.Page.ScreenshotAsync().ConfigureAwait(false), "image/png")),
                ($"trace-{session.User}.zip", async () => sink.AddFile($"trace-{session.User}.zip", await session.StopTracingAsync().ConfigureAwait(false), "application/zip"))).ConfigureAwait(false);
        }
    }

    private async Task<IPage> SetUpAsync(IBrowserContext context, Uri baseUrl)
    {
        await context.AddCookiesAsync([new Cookie { Name = LaminaRuntimeContract.TestIdCookie, Value = _scope.TestId, Url = baseUrl.GetLeftPart(UriPartial.Authority) }]).ConfigureAwait(false);
        await context.Tracing.StartAsync(new TracingStartOptions { Screenshots = true, Snapshots = true, Sources = true }).ConfigureAwait(false);
        context.SetDefaultTimeout(_timeoutMs);
        context.SetDefaultNavigationTimeout(_timeoutMs);
        return await context.NewPageAsync().ConfigureAwait(false);
    }

    // Each piece of evidence is collected on its own, so one that fails, such as the screenshot of a crashed page, costs
    // only itself and a footer line.
    [SuppressMessage("Major Code Smell", "S2221:Exception should not be caught", Justification = "Whatever stops one piece of evidence is reported in the footer instead.")]
    private async Task CollectEachAsync(params (string Name, Func<Task> Collect)[] evidence)
    {
        foreach (var (name, collect) in evidence)
        {
            try
            {
                await collect().ConfigureAwait(false);
            }
            catch (Exception error)
            {
                _scope.AddFooterNote($"{name} failed: {error.Message}");
            }
        }
    }

    private static Task AddTextAsync(IEvidenceSink sink, string name, string value)
    {
        sink.AddText(name, value);
        return Task.CompletedTask;
    }

    private static string PageOf(Session session)
    {
        var url = session.Page.Url;
        return Uri.TryCreate(url, UriKind.Absolute, out var page) && (page.Scheme == Uri.UriSchemeHttp || page.Scheme == Uri.UriSchemeHttps)
            ? page.PathAndQuery
            : url;
    }

    private string Baggage(string user) =>
        $"{LaminaBaggage.TestIdKey}={Uri.EscapeDataString(_scope.TestId)},{LaminaBaggage.UserKey}={Uri.EscapeDataString(user)}";

    private sealed class Session(string user, IBrowserContext context, IPage page)
    {
        public string User { get; } = user;

        public IBrowserContext Context { get; } = context;

        public IPage Page { get; } = page;

        public async Task<byte[]> StopTracingAsync()
        {
            var tracePath = Path.Combine(Path.GetTempPath(), $"lamina-trace-{Guid.NewGuid():N}.zip");
            try
            {
                await Context.Tracing.StopAsync(new TracingStopOptions { Path = tracePath }).ConfigureAwait(false);
                return await File.ReadAllBytesAsync(tracePath).ConfigureAwait(false);
            }
            finally
            {
                File.Delete(tracePath);
            }
        }
    }
}
