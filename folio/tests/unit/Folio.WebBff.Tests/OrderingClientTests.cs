using System.Collections.Concurrent;
using System.Net;
using System.Security.Claims;
using Folio.ServiceDefaults;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.WebBff.Tests;

public sealed class OrderingClientTests : IAsyncDisposable
{
    private readonly FakeOrdering _ordering = new();
    private readonly WebApplication _app;

    public OrderingClientTests()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Clients:Catalogue"] = "http://catalogue",
            ["Clients:Ordering"] = "http://ordering",
        });
        builder.AddServiceDefaults();
        builder.AddFolioServiceClients();
        builder.Services.AddHttpClient<OrderingClient>().ConfigurePrimaryHttpMessageHandler(() => _ordering);
        _app = builder.Build();
        _app.Services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(BffAuthentication.SubjectClaim, "chris"), new Claim(BffAuthentication.EmailClaim, "chris@folio.test")],
                authenticationType: "test")),
        };
    }

    [Fact]
    public async Task APlacementWhoseAnswerIsLostIsSentAgainWithTheSameKeyAndBody()
    {
        _ordering.LoseTheNextAnswer();
        _ordering.Answers.Enqueue(HttpStatusCode.Created);

        using var response = await Client().PlaceOrderAsync(new PlaceOrderRequest(Guid.NewGuid(), 1, "visa"), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var requests = _ordering.Requests;
        requests.Count.ShouldBe(2);
        requests[0].IdempotencyKey.ShouldHaveSingleItem();
        requests[1].IdempotencyKey.ShouldBe(requests[0].IdempotencyKey);
        requests[0].Body.ShouldNotBeEmpty();
        requests[1].Body.ShouldBe(requests[0].Body);
    }

    [Fact]
    public async Task APlacementOrderingFailsIsRetriedWithTheSameIdempotencyKey()
    {
        _ordering.Answers.Enqueue(HttpStatusCode.ServiceUnavailable);
        _ordering.Answers.Enqueue(HttpStatusCode.Created);

        using var response = await Client().PlaceOrderAsync(new PlaceOrderRequest(Guid.NewGuid(), 1, "visa"), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var keys = _ordering.Requests.Select(r => r.IdempotencyKey).ToList();
        keys.Count.ShouldBe(2);
        keys[1].ShouldBe(keys[0]);
    }

    [Fact]
    public async Task EachPlacementHasItsOwnIdempotencyKey()
    {
        using var first = await Client().PlaceOrderAsync(new PlaceOrderRequest(Guid.NewGuid(), 1, "visa"), TestContext.Current.CancellationToken);
        using var second = await Client().PlaceOrderAsync(new PlaceOrderRequest(Guid.NewGuid(), 1, "visa"), TestContext.Current.CancellationToken);

        var keys = _ordering.Requests.Select(r => r.IdempotencyKey.Single()).ToList();
        keys.Count.ShouldBe(2);
        keys[1].ShouldNotBe(keys[0]);
    }

    [Fact]
    public async Task ARetriedReadNamesTheUserOnce()
    {
        _ordering.Answers.Enqueue(HttpStatusCode.ServiceUnavailable);
        _ordering.Answers.Enqueue(HttpStatusCode.OK);

        using var response = await Client().GetOrderAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        _ordering.Requests.Select(r => r.Subject).ShouldBe([["chris"], ["chris"]]);
        _ordering.Requests.Select(r => r.Email).ShouldBe([["chris@folio.test"], ["chris@folio.test"]]);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        _ordering.Dispose();
    }

    private OrderingClient Client() => _app.Services.GetRequiredService<OrderingClient>();

    private sealed record OrderingRequest(string[] Subject, string[] Email, string[] IdempotencyKey, string Body);

    private sealed class FakeOrdering : HttpMessageHandler
    {
        private readonly ConcurrentQueue<OrderingRequest> _requests = new();
        private int _loseTheNextAnswer;

        internal ConcurrentQueue<HttpStatusCode> Answers { get; } = new();

        internal IReadOnlyList<OrderingRequest> Requests => [.. _requests];

        internal void LoseTheNextAnswer() => Interlocked.Exchange(ref _loseTheNextAnswer, 1);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            _requests.Enqueue(new OrderingRequest(
                Values(request, FolioServiceClients.SubjectHeader),
                Values(request, FolioServiceClients.CustomerEmailHeader),
                Values(request, FolioServiceClients.IdempotencyKeyHeader),
                body));
            if (Interlocked.Exchange(ref _loseTheNextAnswer, 0) == 1)
            {
                throw new HttpRequestException("The connection dropped before Ordering answered.");
            }

            return new HttpResponseMessage(Answers.TryDequeue(out var status) ? status : HttpStatusCode.OK)
            {
                Content = new StringContent("{}"),
            };
        }

        private static string[] Values(HttpRequestMessage request, string header) =>
            request.Headers.TryGetValues(header, out var values) ? [.. values] : [];
    }
}
