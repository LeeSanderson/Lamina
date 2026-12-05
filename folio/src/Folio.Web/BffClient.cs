using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Json;

namespace Folio.Web;

// The Web BFF's API, the only origin the app calls. A 401 from any call means the session has gone: the app shows the
// sign-in prompt instead of an error.
internal sealed class BffClient(HttpClient http, UserSession session)
{
    internal async Task LoadUserAsync()
    {
        using var response = await http.GetAsync(new Uri("api/me", UriKind.Relative));
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            session.SignedOut();
            return;
        }

        response.EnsureSuccessStatusCode();
        session.SignedIn((await response.Content.ReadFromJsonAsync<SignedInUser>())!);
    }

    internal Task<BookView?> GetBookAsync(Guid id) => GetAsync<BookView>($"api/books/{id}");

    internal Task<OrderView?> GetOrderAsync(Guid id) => GetAsync<OrderView>($"api/orders/{id}");

    internal async Task<PlaceOrderResult> PlaceOrderAsync(Guid bookId, int quantity, string cardToken)
    {
        using var response = await http.PostAsJsonAsync(new Uri("api/orders", UriKind.Relative), new { bookId, quantity, cardToken });
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            session.SignedOut();
            return new PlaceOrderResult(OrderId: null, Problem: null);
        }

        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.Conflict)
        {
            return new PlaceOrderResult(OrderId: null, await ProblemTitleAsync(response));
        }

        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<OrderView>();
        return new PlaceOrderResult(order!.Id, Problem: null);
    }

    internal async Task<OverrideResult> OverridePriceAsync(Guid bookId, decimal price)
    {
        using var response = await http.PutAsJsonAsync(new Uri($"api/staff/books/{bookId}/price", UriKind.Relative), new { price });
        switch (response.StatusCode)
        {
            case HttpStatusCode.Unauthorized:
                session.SignedOut();
                return new OverrideResult(Applied: false, NotAuthorised: false, Problem: null);
            case HttpStatusCode.Forbidden:
                return new OverrideResult(Applied: false, NotAuthorised: true, Problem: null);
            case HttpStatusCode.BadRequest or HttpStatusCode.NotFound:
                return new OverrideResult(Applied: false, NotAuthorised: false, await ProblemTitleAsync(response));
            default:
                response.EnsureSuccessStatusCode();
                return new OverrideResult(Applied: true, NotAuthorised: false, Problem: null);
        }
    }

    private static async Task<string> ProblemTitleAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentLength is > 0 || response.Content.Headers.ContentType is not null)
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>();
            if (!string.IsNullOrWhiteSpace(problem?.Title))
            {
                return problem.Title;
            }
        }

        return response.StatusCode == HttpStatusCode.NotFound ? "Not found" : $"The request failed ({response.StatusCode:D})";
    }

    [SuppressMessage("Critical Code Smell", "S4018:Generic methods should provide type parameters", Justification = "Reads the body as the type the caller states, like ReadFromJsonAsync<T>.")]
    private async Task<T?> GetAsync<T>(string path)
        where T : class
    {
        using var response = await http.GetAsync(new Uri(path, UriKind.Relative));
        switch (response.StatusCode)
        {
            case HttpStatusCode.Unauthorized:
                session.SignedOut();
                return null;
            case HttpStatusCode.NotFound:
                return null;
            default:
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<T>();
        }
    }

    private sealed record Problem(string? Title);
}

internal sealed record BookView(Guid Id, string Title, decimal Price);

internal sealed record OrderView(Guid Id, decimal Amount, string Status, string? Reason);

internal sealed record OverrideResult(bool Applied, bool NotAuthorised, string? Problem);

internal sealed record PlaceOrderResult(Guid? OrderId, string? Problem);
