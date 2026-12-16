namespace Lamina;

internal sealed class BorrowedSut(ISystemUnderTest inner) : ISystemUnderTest
{
    public IReadOnlyDictionary<string, string> Metadata => inner.Metadata;

    public IReadOnlyCollection<string> EndpointNames => inner.EndpointNames;

    public IReadOnlyCollection<string> ConnectionStringNames => inner.ConnectionStringNames;

    public TimeSpan? ReadyTimeout => inner.ReadyTimeout;

    public Uri Endpoint(string name) => inner.Endpoint(name);

    public string ConnectionString(string name) => inner.ConnectionString(name);

    public Task WaitUntilReadyAsync(CancellationToken ct) => inner.WaitUntilReadyAsync(ct);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
