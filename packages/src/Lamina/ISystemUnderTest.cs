namespace Lamina;

/// <summary>
/// The system a suite's specs exercise, seen from outside through its named endpoints.
/// </summary>
public interface ISystemUnderTest : IAsyncDisposable
{
    IReadOnlyDictionary<string, string> Metadata { get; }

    /// <summary>
    /// Gets the names <see cref="Endpoint"/> resolves, for the run's start-up diagnostics. When it lists any, the run fails at
    /// start-up if an endpoint the suite requires (<see cref="LaminaBuilder.RequireEndpoint(string)"/>) isn't among them.
    /// </summary>
    IReadOnlyCollection<string> EndpointNames => [];

    /// <summary>
    /// Gets the names <see cref="ConnectionString"/> resolves. The run fails at start-up if a connection string the suite
    /// requires (<see cref="LaminaBuilder.RequireConnectionString(string)"/>) isn't among them.
    /// </summary>
    IReadOnlyCollection<string> ConnectionStringNames => [];

    /// <summary>
    /// Gets how long the provider waits for the SUT to be ready, which also bounds the runtime check
    /// (<see cref="LaminaBuilder.ExpectRuntime"/>). When it's <see langword="null"/>, the run uses <c>Lamina:Sut:ReadyTimeout</c>,
    /// else 60 s, scaled by <c>Lamina:TimeoutMultiplier</c>.
    /// </summary>
    TimeSpan? ReadyTimeout => null;

    Uri Endpoint(string name);

    /// <summary>
    /// Gets the connection string of a SUT resource that isn't an HTTP endpoint, such as <c>kafka</c>. An unknown name throws,
    /// listing the known ones.
    /// </summary>
    string ConnectionString(string name) =>
        throw new ArgumentException(
            $"The SUT has no connection string named '{name}'. Known: {(ConnectionStringNames.Count > 0 ? string.Join(", ", ConnectionStringNames) : "none")}.",
            nameof(name));

    Task WaitUntilReadyAsync(CancellationToken ct);
}
