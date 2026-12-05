using System.Text.Json.Nodes;
using System.Threading.Channels;

namespace Folio.Notifications.Tests;

// The email gateway's API. It answers the nth call with the test's answer for n, and remembers when each call came by the fake clock.
internal sealed class FakeEmailGateway(TimeProvider clock, Func<int, HttpResponseMessage> answer) : HttpMessageHandler
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly Channel<GatewayCall> _unread = Channel.CreateUnbounded<GatewayCall>();
    private readonly List<GatewayCall> _calls = [];
    private readonly Lock _gate = new();

    internal IReadOnlyList<GatewayCall> Calls
    {
        get
        {
            lock (_gate)
            {
                return [.. _calls];
            }
        }
    }

    internal async Task<GatewayCall> NextCallAsync()
    {
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        patience.CancelAfter(Patience);
        return await _unread.Reader.ReadAsync(patience.Token);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
        var call = new GatewayCall(clock.GetUtcNow(), request.Method, request.RequestUri!.AbsolutePath, body);
        int number;
        lock (_gate)
        {
            _calls.Add(call);
            number = _calls.Count;
        }

        _unread.Writer.TryWrite(call);
        return answer(number);
    }
}

internal sealed record GatewayCall(DateTimeOffset At, HttpMethod Method, string Path, JsonNode? Body)
{
    internal string? To => Body?["to"]?.GetValue<string>();
}
