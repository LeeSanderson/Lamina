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
        var session = new Session(user, context);
        _sessions.Add(session);
        if (_sessions.Count == 1)
        {
            _scope.Enlist(this);
        }

        await context.AddCookiesAsync([new Cookie { Name = "lamina-test", Value = _scope.TestId, Url = baseUrl.GetLeftPart(UriPartial.Authority) }]).ConfigureAwait(false);
        await context.Tracing.StartAsync(new TracingStartOptions { Screenshots = true, Snapshots = true, Sources = true }).ConfigureAwait(false);
        context.SetDefaultTimeout(_timeoutMs);
        context.SetDefaultNavigationTimeout(_timeoutMs);
        session.Page = await context.NewPageAsync().ConfigureAwait(false);
        return session.Page;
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
            await session.CollectAsync(sink).ConfigureAwait(false);
        }
    }

    private static string PageOf(Session session)
    {
        var url = session.Page?.Url ?? "none";
        return Uri.TryCreate(url, UriKind.Absolute, out var page) && (page.Scheme == Uri.UriSchemeHttp || page.Scheme == Uri.UriSchemeHttps)
            ? page.PathAndQuery
            : url;
    }

    private string Baggage(string user) =>
        $"{LaminaBaggage.TestIdKey}={Uri.EscapeDataString(_scope.TestId)},{LaminaBaggage.UserKey}={Uri.EscapeDataString(user)}";

    private sealed class Session(string user, IBrowserContext context)
    {
        public string User { get; } = user;

        public IBrowserContext Context { get; } = context;

        public IPage? Page { get; set; }

        public async Task CollectAsync(IEvidenceSink sink)
        {
            if (Page is not null)
            {
                sink.AddText($"url-{User}", Page.Url);
                sink.AddFile($"screenshot-{User}.png", await Page.ScreenshotAsync().ConfigureAwait(false), "image/png");
            }

            var tracePath = Path.Combine(Path.GetTempPath(), $"lamina-trace-{Guid.NewGuid():N}.zip");
            try
            {
                await Context.Tracing.StopAsync(new TracingStopOptions { Path = tracePath }).ConfigureAwait(false);
                sink.AddFile($"trace-{User}.zip", await File.ReadAllBytesAsync(tracePath).ConfigureAwait(false), "application/zip");
            }
            finally
            {
                File.Delete(tracePath);
            }
        }
    }
}
