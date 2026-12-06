using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using StackExchange.Redis;

namespace Folio.Catalogue.Tests;

public sealed class PublisherWebhookTests : IAsyncDisposable
{
    private readonly string _database = Guid.NewGuid().ToString();
    private readonly RecordingLogs _logs = new();
    private WebApplication? _app;

    [Fact]
    public async Task APriceChangeInAnotherCurrencyIsAnswered400()
    {
        var response = await PostAsync(new { type = "price.changed", isbn = "978-0441013593", price = 9.99m, currency = "USD" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("Folio prices books in GBP only.");
    }

    [Theory]
    [InlineData(null, "9.99")]
    [InlineData("978-0441013593", "-0.01")]
    public async Task APriceChangeWithoutAnIsbnOrWithANegativePriceIsAnswered400(string? isbn, string price)
    {
        var response = await PostAsync(new { type = "price.changed", isbn, price = decimal.Parse(price, CultureInfo.InvariantCulture), currency = "GBP" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AnotherTypeOfPushIsAnswered204AndIgnored()
    {
        var response = await PostAsync(new { type = "title.added", isbn = "978-0441013593", currency = "EUR" });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        _logs.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task APriceChangeForAnIsbnFolioDoesNotStockIsAnswered204AndLogged()
    {
        await AStockedBookAsync("978-0441013593");

        var response = await PostAsync(new { type = "price.changed", isbn = "978-0000000000", price = 8.00m, currency = "GBP" });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        _logs.Messages.ShouldBe(["The publisher changed the price of ISBN 978-0000000000, which Folio doesn't stock; ignored."]);
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }

        _logs.Dispose();
    }

    private async Task<HttpResponseMessage> PostAsync(object pushed)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders().AddProvider(_logs);
        builder.Services.AddDbContext<CatalogueDbContext>(options => options.UseInMemoryDatabase(_database));
        builder.Services.AddSingleton(Substitute.For<IConnectionMultiplexer>());
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<BookCache>();
        builder.Services.AddScoped<BookPrices>();
        _app = builder.Build();
        _app.MapPublisherWebhook();
        await _app.StartAsync(TestContext.Current.CancellationToken);
        using var client = _app.GetTestClient();
        return await client.PostAsJsonAsync(new Uri("/webhooks/publisher", UriKind.Relative), pushed, TestContext.Current.CancellationToken);
    }

    private async Task AStockedBookAsync(string isbn)
    {
        await using var db = new CatalogueDbContext(new DbContextOptionsBuilder<CatalogueDbContext>().UseInMemoryDatabase(_database).Options);
        db.Books.Add(new Book { Id = Guid.NewGuid(), Title = "Dune", Isbn = isbn, Price = 9.99m, OnHand = 5 });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    // Only the webhook's own log lines: the framework's categories are left out.
    private sealed class RecordingLogs : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _messages = new();

        public IReadOnlyList<string> Messages => [.. _messages];

        public ILogger CreateLogger(string categoryName) =>
            categoryName.StartsWith("Folio.", StringComparison.Ordinal) ? new Recorder(_messages) : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public void Dispose()
        {
        }

        private sealed class Recorder(ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                messages.Enqueue(formatter(state, exception));
        }
    }
}
