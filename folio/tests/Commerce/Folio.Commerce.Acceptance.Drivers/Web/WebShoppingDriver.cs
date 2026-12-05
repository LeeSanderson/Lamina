using System.Globalization;
using Folio.Commerce.Acceptance.Dsl;
using Microsoft.Playwright;

namespace Folio.Commerce.Acceptance.Drivers.Web;

internal sealed class WebShoppingDriver(WebSessions sessions) : IShoppingDriver
{
    private const string OrdersSegment = "orders/";

    public Task SignInAsync(string user) => sessions.SignInAsync(user);

    public async Task<string> PlaceOrderAsync(string bookId, int quantity, string cardToken)
    {
        var page = sessions.Page;
        await page.GotoAsync($"books/{bookId}");
        await page.GetByTestId("book-quantity").FillAsync(quantity.ToString(CultureInfo.InvariantCulture));
        await page.GetByTestId("book-card").FillAsync(cardToken);
        await page.GetByTestId("book-place-order").ClickAsync();

        var error = page.GetByTestId("book-order-error");
        await page.GetByTestId("order-status").Or(error).WaitForAsync();
        if (await error.IsVisibleAsync())
        {
            throw new InvalidOperationException($"The web app didn't place the order: {await error.TextContentAsync()}");
        }

        return OrderShownOn(page)
            ?? throw new InvalidOperationException($"The web app shows an order status on {page.Url}, which isn't an order page.");
    }

    public async Task<PlacedOrder> ReadOrderAsync(string orderId)
    {
        var page = sessions.Page;
        if (!string.Equals(OrderShownOn(page), orderId, StringComparison.OrdinalIgnoreCase))
        {
            await page.GotoAsync($"{OrdersSegment}{orderId}");
        }

        var status = await page.GetByTestId("order-status").TextContentAsync();
        var reason = page.GetByTestId("order-reason");
        var reasonText = await reason.CountAsync() > 0 ? await reason.TextContentAsync() : null;
        return new PlacedOrder(ShownText.Status(status), reasonText is null ? null : ShownText.Reason(reasonText));
    }

    // Loads the book page afresh on every read, as a customer reloading it would.
    public async Task<decimal> ReadPriceAsync(string bookId)
    {
        var page = sessions.Page;
        await page.GotoAsync($"books/{bookId}");
        return ShownText.Price(await page.GetByTestId("book-price").TextContentAsync());
    }

    private static string? OrderShownOn(IPage page)
    {
        var segments = new Uri(page.Url).Segments;
        return segments.Length >= 2 && string.Equals(segments[^2], OrdersSegment, StringComparison.Ordinal) ? segments[^1] : null;
    }
}
