using System.Net;
using Folio.Commerce.Acceptance.Dsl;
using Lamina.Drivers.Http;

namespace Folio.Commerce.Acceptance.Drivers;

internal sealed class ApiPricingDriver(WebBffClient bff, ApiSession session) : IPricingDriver
{
    public async Task SignInAsync(string user)
    {
        await bff.SignInAsync(user);
        session.ActAs(user);
    }

    public async Task<PriceOverride> OverridePriceAsync(string bookId, decimal price)
    {
        using var response = await bff.PutAsync(session.User, $"api/staff/books/{bookId}/price", new OverridePriceRequest(price));
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            return PriceOverride.Refused;
        }

        await response.ReadJsonAsync<BookPriced>(CancellationToken.None);
        return PriceOverride.Applied;
    }

    private sealed record OverridePriceRequest(decimal Price);

    private sealed record BookPriced(Guid Id, decimal Price);
}
