using System.Globalization;
using Folio.Commerce.Acceptance.Dsl;

namespace Folio.Commerce.Acceptance.Drivers.Web;

// The staff area's book page. Someone who isn't staff never sees its form, only the not-authorised view.
internal sealed class WebPricingDriver(WebSessions sessions) : IPricingDriver
{
    public Task SignInAsync(string user) => sessions.SignInAsync(user);

    public async Task<PriceOverride> OverridePriceAsync(string bookId, decimal price)
    {
        var page = sessions.Page;
        await page.GotoAsync($"staff/books/{bookId}");

        var priceInput = page.GetByTestId("staff-price");
        var notAuthorised = page.GetByTestId("not-authorised");
        await priceInput.Or(notAuthorised).WaitForAsync();
        if (await notAuthorised.IsVisibleAsync())
        {
            return PriceOverride.Refused;
        }

        await priceInput.FillAsync(price.ToString(CultureInfo.InvariantCulture));
        await page.GetByTestId("staff-override-price").ClickAsync();

        var applied = page.GetByTestId("staff-price-applied");
        var error = page.GetByTestId("staff-price-error");
        await applied.Or(error).Or(notAuthorised).WaitForAsync();
        if (await applied.IsVisibleAsync())
        {
            return PriceOverride.Applied;
        }

        return await notAuthorised.IsVisibleAsync()
            ? PriceOverride.Refused
            : throw new InvalidOperationException($"The web app didn't override the price: {await error.TextContentAsync()}");
    }
}
