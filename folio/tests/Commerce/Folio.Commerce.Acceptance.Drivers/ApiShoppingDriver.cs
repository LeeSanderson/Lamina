using Folio.Commerce.Acceptance.Dsl;

namespace Folio.Commerce.Acceptance.Drivers;

internal sealed class ApiShoppingDriver(WebBffClient bff, ApiSession session) : IShoppingDriver
{
    public async Task SignInAsync(string user)
    {
        await bff.SignInAsync(user);
        session.ActAs(user);
    }

    public async Task<string> PlaceOrderAsync(string bookId, int quantity, string cardToken)
    {
        var order = await bff.PostAsync<OrderView>(session.User, "api/orders", new PlaceOrderRequest(Guid.Parse(bookId), quantity, cardToken));
        return order.Id.ToString();
    }

    public async Task<PlacedOrder> ReadOrderAsync(string orderId)
    {
        var order = await bff.GetAsync<OrderView>(session.User, $"api/orders/{orderId}");
        return new PlacedOrder(order.Status, order.Reason);
    }

    public async Task<decimal> ReadPriceAsync(string bookId)
    {
        var book = await bff.GetAsync<BookView>(session.User, $"api/books/{bookId}");
        return book.Price;
    }

    private sealed record PlaceOrderRequest(Guid BookId, int Quantity, string CardToken);

    private sealed record OrderView(Guid Id, string Status, string? Reason);

    private sealed record BookView(decimal Price);
}
