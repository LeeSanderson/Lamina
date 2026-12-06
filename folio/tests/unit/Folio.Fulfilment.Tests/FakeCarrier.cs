using System.Text.Json.Nodes;
using System.Threading.Channels;

namespace Folio.Fulfilment.Tests;

// The carrier's booking API. It answers the nth call with the test's answer for n, and remembers when each call came by the fake clock.
internal sealed class FakeCarrier(TimeProvider clock, Func<int, HttpResponseMessage> answer) : HttpMessageHandler
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly Channel<CarrierCall> _unread = Channel.CreateUnbounded<CarrierCall>();
    private readonly List<CarrierCall> _calls = [];
    private readonly Lock _gate = new();

    internal IReadOnlyList<CarrierCall> Calls
    {
        get
        {
            lock (_gate)
            {
                return [.. _calls];
            }
        }
    }

    internal async Task<CarrierCall> NextCallAsync()
    {
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        patience.CancelAfter(Patience);
        return await _unread.Reader.ReadAsync(patience.Token);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
        var idempotencyKey = request.Headers.TryGetValues("Idempotency-Key", out var keys) ? string.Join(",", keys) : null;
        var call = new CarrierCall(clock.GetUtcNow(), request.Method, request.RequestUri!.AbsolutePath, idempotencyKey, body);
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

internal sealed record CarrierCall(DateTimeOffset At, HttpMethod Method, string Path, string? IdempotencyKey, JsonNode? Body)
{
    internal string? Reference => Body?["reference"]?.GetValue<string>();
}
