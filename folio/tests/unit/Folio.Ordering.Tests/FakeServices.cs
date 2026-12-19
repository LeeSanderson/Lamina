using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;

namespace Folio.Ordering.Tests;

internal sealed class FakeServices : HttpMessageHandler
{
    internal const decimal BookPrice = 9.99m;

    private readonly ConcurrentQueue<string> _calls = new();
    private readonly ConcurrentDictionary<string, Guid> _customers = new(StringComparer.Ordinal);

    internal ConcurrentQueue<HttpStatusCode> PaymentAnswers { get; } = new();

    internal IReadOnlyList<string> Calls => [.. _calls];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        _calls.Enqueue($"{request.Method} {request.RequestUri.Host}{path}");
        return Task.FromResult((request.RequestUri.Host, path.Split('/', StringSplitOptions.RemoveEmptyEntries)) switch
        {
            ("customers", ["customers", var subject]) => Json(new { id = CustomerId(subject) }),
            ("catalogue", ["books", var bookId]) => Json(new { id = Guid.Parse(bookId), price = BookPrice }),
            ("catalogue", ["reservations", ..]) => new HttpResponseMessage(HttpStatusCode.OK),
            ("payments", ["payments"]) => PaymentAnswers.TryDequeue(out var status)
                ? new HttpResponseMessage(status)
                : Json(new { reference = "folio-payment", outcome = "Pending" }),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });
    }

    private Guid CustomerId(string subject) => _customers.GetOrAdd(subject, _ => Guid.NewGuid());

    private static HttpResponseMessage Json(object body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
}
