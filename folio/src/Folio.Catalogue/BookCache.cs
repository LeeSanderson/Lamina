using System.Text.Json;
using StackExchange.Redis;

namespace Folio.Catalogue;

internal sealed class BookCache(IConnectionMultiplexer redis, TimeProvider time)
{
    private static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan KeptFor = TimeSpan.FromHours(1);

    internal async Task<CachedBook?> FreshAsync(Guid bookId)
    {
        var stored = await redis.GetDatabase().StringGetAsync(Key(bookId));
        if (stored.IsNullOrEmpty)
        {
            return null;
        }

        var cached = JsonSerializer.Deserialize<CachedBook>(stored.ToString(), JsonSerializerOptions.Web);
        return cached is not null && time.GetUtcNow() - cached.FetchedAt < FreshFor ? cached : null;
    }

    internal Task StoreAsync(Guid bookId, string title, decimal price) =>
        redis.GetDatabase().StringSetAsync(
            Key(bookId),
            JsonSerializer.Serialize(new CachedBook(title, price, time.GetUtcNow()), JsonSerializerOptions.Web),
            KeptFor);

    internal Task RemoveAsync(Guid bookId) => redis.GetDatabase().KeyDeleteAsync(Key(bookId));

    private static RedisKey Key(Guid bookId) => $"catalogue:book:{bookId:D}";
}

internal sealed record CachedBook(string Title, decimal Price, DateTimeOffset FetchedAt);
