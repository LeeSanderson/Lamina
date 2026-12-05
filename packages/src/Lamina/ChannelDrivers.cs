using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

/// <summary>
/// The run's capabilities, those registered with <see cref="LaminaBuilder.AddDriver{TCapability, TDriver}"/>, and their
/// default channel drivers. Extension packages use it to pin a consumer to the default channel.
/// </summary>
public sealed class ChannelDrivers
{
    private readonly IReadOnlySet<Type> _capabilities;

    internal ChannelDrivers(IReadOnlySet<Type> capabilities, string defaultChannel)
    {
        _capabilities = capabilities;
        DefaultChannel = defaultChannel;
    }

    public string DefaultChannel { get; }

    public bool IsCapability(Type type) => _capabilities.Contains(type);

    /// <summary>
    /// Resolves <paramref name="capability"/>'s default channel driver from a spec's <paramref name="services"/>, whatever the
    /// spec's channel. Unlike resolving the capability itself, this never falls back, so it adds no footer note.
    /// </summary>
    public object DefaultChannelDriver(IServiceProvider services, Type capability) =>
        services.GetRequiredKeyedService(capability, DefaultChannel);
}
