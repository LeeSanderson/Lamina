namespace Folio.WebBff;

internal sealed class OrderingClient(HttpClient http)
{
    internal async Task<HttpResponseMessage> PlaceOrderAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        using var placement = new HttpRequestMessage(HttpMethod.Post, new Uri("orders", UriKind.Relative))
        {
            Content = JsonContent.Create(request),
        };
        placement.Headers.Add(FolioServiceClients.IdempotencyKeyHeader, Guid.CreateVersion7().ToString());
        return await http.SendAsync(placement, cancellationToken);
    }

    internal async Task<HttpResponseMessage> GetOrderAsync(Guid id, CancellationToken cancellationToken) =>
        await http.GetAsync(new Uri($"orders/{id}", UriKind.Relative), cancellationToken);
}
