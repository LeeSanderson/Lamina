using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

/// <summary>
/// Declares a suite's channels, system under test and services. Extension packages add to <see cref="Services"/>.
/// </summary>
public sealed class LaminaBuilder
{
    private static readonly TimeSpan DefaultReadyTimeout = TimeSpan.FromSeconds(60);

    private readonly IConfigurationRoot _configuration;
    private readonly SutBuilder _sut;
    private readonly List<string> _channels = [];
    private readonly CapabilityChannels _capabilities = new();
    private readonly RequiredSutNames _requiredEndpoints = RequiredSutNames.Endpoints();
    private readonly RequiredSutNames _requiredConnectionStrings = RequiredSutNames.ConnectionStrings();
    private readonly RuntimeCheck _runtimeCheck = new();
    private string? _defaultChannel;

    internal LaminaBuilder(IConfigurationRoot configuration)
    {
        _configuration = configuration;
        _sut = new SutBuilder(configuration);
    }

    public IServiceCollection Services { get; } = new ServiceCollection();

    public IConfiguration Configuration => _configuration;

    public LaminaBuilder UseSut(Action<SutBuilder> configure)
    {
        configure(_sut);
        return this;
    }

    public LaminaBuilder AddChannel(string name) => AddChannel(name, isDefault: false);

    public LaminaBuilder AddChannel(string name, bool isDefault)
    {
        if (_channels.Contains(name, StringComparer.Ordinal))
        {
            throw new InvalidOperationException($"Channel '{name}' is already added.");
        }

        if (isDefault && _defaultChannel is not null)
        {
            throw new InvalidOperationException($"Channel '{_defaultChannel}' is already the default, so '{name}' can't be.");
        }

        _channels.Add(name);
        if (isDefault)
        {
            _defaultChannel = name;
        }

        return this;
    }

    /// <summary>
    /// Registers <typeparamref name="TDriver"/> as the <typeparamref name="TCapability"/> driver on <paramref name="channel"/>, one instance per spec.
    /// A spec on a channel with no driver for the capability gets the default channel's driver, and its footer notes the fallback.
    /// </summary>
    [SuppressMessage("Critical Code Smell", "S4018:Generic methods should provide type parameters", Justification = "A registration: the caller always names the capability and its driver.")]
    public LaminaBuilder AddDriver<TCapability, TDriver>(string channel)
        where TCapability : class
        where TDriver : class, TCapability
    {
        _capabilities.Add<TCapability, TDriver>(Services, channel);
        return this;
    }

    /// <summary>
    /// Declares that <paramref name="consumer"/>, such as an arrangement DSL, always uses the default channel's driver for each
    /// of <paramref name="dependencies"/> that is a capability. The run fails at start, before the SUT starts, when one of those
    /// capabilities has no default channel driver; the message begins with <paramref name="consumer"/>. Resolve the drivers
    /// with <see cref="ChannelDrivers"/>.
    /// </summary>
    public LaminaBuilder PinToDefaultChannel(string consumer, params Type[] dependencies)
    {
        _capabilities.Pin(consumer, dependencies);
        return this;
    }

    /// <summary>
    /// Declares that the suite uses the SUT endpoint <paramref name="name"/>. The run fails at start-up, before readiness, when
    /// the started SUT lists its endpoints and this one isn't among them. Extension packages call it for the endpoints they register.
    /// </summary>
    public LaminaBuilder RequireEndpoint(string name)
    {
        _requiredEndpoints.Add(name);
        return this;
    }

    /// <summary>
    /// Declares a needed SUT endpoint whose name comes from the run's services, read once the SUT has started.
    /// </summary>
    public LaminaBuilder RequireEndpoint(Func<IServiceProvider, string> name)
    {
        _requiredEndpoints.Add(name);
        return this;
    }

    /// <summary>
    /// Declares that the suite uses the SUT connection string <paramref name="name"/>, such as <c>kafka</c>. The run fails at
    /// start-up, before readiness, when the started SUT doesn't have it. Extension packages call it for the resources they use.
    /// </summary>
    public LaminaBuilder RequireConnectionString(string name)
    {
        _requiredConnectionStrings.Add(name);
        return this;
    }

    /// <summary>
    /// Opts in to the runtime check: once the SUT is ready, and before run-start hooks, each named endpoint's
    /// <c>GET /_lamina/echo</c> must echo a test ID sent in a <c>baggage</c> header and in a <c>lamina-test</c> cookie, with
    /// <c>Lamina:Runtime:Secret</c> in the <c>Lamina-Secret</c> header. Probes retry until they answer, within the SUT's ready
    /// timeout; a failure fails the run with one line per service. With no endpoints named, the check doesn't run.
    /// </summary>
    public LaminaBuilder ExpectRuntime(params string[] endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        _runtimeCheck.Add(endpoints);
        foreach (var endpoint in endpoints)
        {
            _requiredEndpoints.Add(endpoint);
        }

        return this;
    }

    internal async Task<LaminaRun> StartAsync(CancellationToken cancellationToken)
    {
        var channels = new ChannelSet(
            _channels,
            _defaultChannel ?? throw new InvalidOperationException("No default channel. Call AddChannel(name, isDefault: true) in the suite's Configure."));
        _capabilities.CheckPins(channels.Default);
        var accessor = new SutAccessor();
        RunServices.Add(Services, _configuration, accessor, channels, _capabilities.Capabilities);
        var services = Services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        ISystemUnderTest? system = null;
        try
        {
            var started = TimeProvider.System.GetTimestamp();
            var runtimeSecret = _runtimeCheck.Secret(_configuration);
            var (providerName, provider) = _sut.Select(services);
            system = await provider.StartAsync(cancellationToken).ConfigureAwait(false);
            accessor.Sut = system;
            _requiredEndpoints.Check(providerName, system, services);
            _requiredConnectionStrings.Check(providerName, system, services);
            await system.WaitUntilReadyAsync(cancellationToken).ConfigureAwait(false);
            if (runtimeSecret is not null)
            {
                var timeout = system.ReadyTimeout ?? _sut.ReadyTimeout(DefaultReadyTimeout);
                await _runtimeCheck.RunAsync(system, services, runtimeSecret, timeout, cancellationToken).ConfigureAwait(false);
            }

            var startLine = RunDiagnostics.StartLine(providerName, system, TimeProvider.System.GetElapsedTime(started), _runtimeCheck.Services);
            foreach (var hook in services.GetServices<IRunStartHook>())
            {
                await hook.OnRunStartAsync(system, cancellationToken).ConfigureAwait(false);
            }

            return new LaminaRun(services, system, channels, new TestIdMinter(), startLine);
        }
        catch
        {
            await services.DisposeAsync().ConfigureAwait(false);
            if (system is not null)
            {
                await system.DisposeAsync().ConfigureAwait(false);
            }

            throw;
        }
    }
}
