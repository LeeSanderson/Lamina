using System.Collections.Concurrent;
using System.Net.WebSockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Lamina.Playwright.IntegrationTests;

// A test page on in-process Kestrel that records every request's correlation. Its page fetches /echo and opens a WebSocket
// on /ws, then shows "done". Endpoint "web" is 127.0.0.1 and "other" is localhost on the same port: a different origin.
internal sealed class TestPageSut : ISystemUnderTest, ISutProvider
{
    private const string Page = """
        <!doctype html>
        <html>
        <body>
          <p data-testid="status">loading</p>
          <script>
            (async () => {
              await fetch('echo');
              await new Promise((resolve, reject) => {
                const socket = new WebSocket(`ws://${location.host}/ws`);
                socket.onmessage = () => { socket.close(); resolve(); };
                socket.onerror = reject;
              });
              document.querySelector('[data-testid=status]').textContent = 'done';
            })();
          </script>
        </body>
        </html>
        """;

    private readonly ConcurrentQueue<SeenRequest> _seen = new();
    private WebApplication? _app;
    private int _port;

    public IReadOnlyDictionary<string, string> Metadata { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

    public IReadOnlyCollection<string> EndpointNames { get; } = ["web", "other"];

    public Uri Endpoint(string name) => name switch
    {
        "web" => new Uri($"http://127.0.0.1:{_port}/"),
        "other" => new Uri($"http://localhost:{_port}/"),
        _ => throw new ArgumentException($"The test page has no endpoint '{name}'.", nameof(name)),
    };

    public IReadOnlyList<SeenRequest> SeenBy(string testId) => [.. _seen.Where(request => string.Equals(request.TestId, testId, StringComparison.Ordinal))];

    public async Task<ISystemUnderTest> StartAsync(CancellationToken ct)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        _app = builder.Build();
        _app.UseWebSockets();
        _app.Use((context, next) =>
        {
            _seen.Enqueue(SeenRequest.From(context.Request));
            return next(context);
        });
        _app.MapGet("/", () => Results.Content(Page, "text/html"));
        _app.MapGet("/echo", () => Results.Text("echo"));
        _app.MapGet("/orders/{id}", (string id) => Results.Content($"<!doctype html><html><body><h1 data-testid=\"order\">Order {id}</h1></body></html>", "text/html"));
        _app.Map("/ws", SayHelloAsync);
        await _app.StartAsync(ct);
        _port = new Uri(_app.Urls.Single()).Port;
        return this;
    }

    public Task WaitUntilReadyAsync(CancellationToken ct) => Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    private static async Task SayHelloAsync(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        await socket.SendAsync("hello"u8.ToArray(), WebSocketMessageType.Text, endOfMessage: true, context.RequestAborted);
        var buffer = new byte[64];
        while (socket.State == WebSocketState.Open)
        {
            var received = await socket.ReceiveAsync(buffer, context.RequestAborted);
            if (received.MessageType == WebSocketMessageType.Close)
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, statusDescription: null, context.RequestAborted);
            }
        }
    }
}

internal sealed record SeenRequest(string Host, string Path, string? TestId, string? User, string? Cookie)
{
    public static SeenRequest From(HttpRequest request)
    {
        var baggage = LaminaBaggage.Parse(request.Headers["baggage"]).ToDictionary(StringComparer.Ordinal);
        return new SeenRequest(
            request.Host.Host,
            request.Path,
            baggage.GetValueOrDefault(LaminaBaggage.TestIdKey),
            baggage.GetValueOrDefault("lamina.user"),
            request.Cookies["lamina-test"]);
    }
}
