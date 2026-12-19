using System.Net;
using System.Net.Http.Json;
using Confluent.Kafka;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Folio.Ordering.Tests;

public sealed class OrderPlacementTests : IAsyncDisposable
{
    private readonly string _database = Guid.NewGuid().ToString();
    private readonly FakeServices _services = new();
    private readonly Guid _bookId = Guid.NewGuid();
    private WebApplication? _app;

    [Fact]
    public async Task ARepeatedPlacementReturnsTheOrderTheFirstPlacedAndPlacesNoOther()
    {
        var key = Guid.CreateVersion7();

        using var first = await PlaceAsync("chris", key);
        using var repeat = await PlaceAsync("chris", key);

        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        repeat.StatusCode.ShouldBe(HttpStatusCode.Created);
        repeat.Headers.Location.ShouldBe(first.Headers.Location);
        (await OrderIdAsync(repeat)).ShouldBe(await OrderIdAsync(first));
        (await OrderCountAsync()).ShouldBe(1);
        _services.Calls.Count(call => call.StartsWith("PUT catalogue/reservations/", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public async Task AKeyAnotherCustomerPlacedWithIsAnswered409AndShowsNothingOfTheirOrder()
    {
        var key = Guid.CreateVersion7();
        using var chris = await PlaceAsync("chris", key);

        using var sam = await PlaceAsync("sam", key);

        sam.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await sam.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldNotContain(key.ToString());
        (await OrderCountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task ARepeatAfterThePaymentCouldNotBeCreatedCreatesItWithoutReservingStockAgain()
    {
        var key = Guid.CreateVersion7();
        _services.PaymentAnswers.Enqueue(HttpStatusCode.BadRequest);
        await Should.ThrowAsync<HttpRequestException>(() => PlaceAsync("chris", key));

        using var repeat = await PlaceAsync("chris", key);

        repeat.StatusCode.ShouldBe(HttpStatusCode.Created);
        _services.Calls.Count(call => call == $"PUT catalogue/reservations/{key}").ShouldBe(1);
        _services.Calls.Count(call => call == "POST payments/payments").ShouldBe(2);
        (await OrderCountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task PlacementsWithoutAKeyAreEachPlaced()
    {
        using var first = await PlaceAsync("chris", key: null);
        using var second = await PlaceAsync("chris", key: null);

        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        second.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await OrderCountAsync()).ShouldBe(2);
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }

        _services.Dispose();
    }

    private async Task<HttpResponseMessage> PlaceAsync(string subject, Guid? key)
    {
        using var client = (await AppAsync()).GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/orders", UriKind.Relative))
        {
            Content = JsonContent.Create(new { bookId = _bookId, quantity = 1, cardToken = "visa" }),
        };
        request.Headers.Add(OrderEndpoints.SubjectHeader, subject);
        request.Headers.Add(OrderEndpoints.CustomerEmailHeader, $"{subject}@folio.test");
        if (key is { } idempotencyKey)
        {
            request.Headers.Add(OrderEndpoints.IdempotencyKeyHeader, idempotencyKey.ToString());
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<Guid> OrderIdAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<OrderId>(TestContext.Current.CancellationToken))!.Id;

    private async Task<int> OrderCountAsync()
    {
        await using var db = new OrderingDbContext(new DbContextOptionsBuilder<OrderingDbContext>().UseInMemoryDatabase(_database).Options);
        return await db.Orders.CountAsync(TestContext.Current.CancellationToken);
    }

    private async Task<WebApplication> AppAsync()
    {
        if (_app is not null)
        {
            return _app;
        }

        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Clients:Customers"] = "http://customers",
            ["Clients:Catalogue"] = "http://catalogue",
            ["Clients:Payments"] = "http://payments",
        });
        builder.Services.AddDbContext<OrderingDbContext>(options => options.UseInMemoryDatabase(_database));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.AddServiceClients();
        foreach (var name in new[] { nameof(CustomersClient), nameof(CatalogueClient), nameof(PaymentsClient) })
        {
            builder.Services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(() => _services);
        }

        builder.Services.AddSingleton(Substitute.For<IProducer<string, byte[]>>());
        builder.Services.AddSingleton<OrderEventPublisher>();
        builder.Services.AddScoped<OrderBook>();
        _app = builder.Build();
        _app.MapOrderEndpoints();
        await _app.StartAsync(TestContext.Current.CancellationToken);
        return _app;
    }

    private sealed record OrderId(Guid Id);
}
