using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

// Each capability's driver channels, and the consumers pinned to the default channel, checked once every driver is registered.
internal sealed class CapabilityChannels
{
    private readonly Dictionary<Type, List<string>> _channels = [];
    private readonly List<(string Consumer, Type[] Dependencies)> _pins = [];

    internal IEnumerable<Type> Capabilities => _channels.Keys;

    [SuppressMessage("Critical Code Smell", "S4018:Generic methods should provide type parameters", Justification = "A registration: the caller always names the capability and its driver.")]
    internal void Add<TCapability, TDriver>(IServiceCollection services, string channel)
        where TCapability : class
        where TDriver : class, TCapability
    {
        services.AddKeyedScoped<TCapability, TDriver>(channel);
        if (!_channels.TryGetValue(typeof(TCapability), out var driverChannels))
        {
            driverChannels = [];
            _channels.Add(typeof(TCapability), driverChannels);
            services.AddScoped(sp => DriverResolver.For<TCapability>(sp, driverChannels));
        }

        driverChannels.Add(channel);
    }

    internal void Pin(string consumer, Type[] dependencies) => _pins.Add((consumer, dependencies));

    internal void CheckPins(string defaultChannel)
    {
        foreach (var (consumer, dependencies) in _pins)
        {
            foreach (var capability in dependencies)
            {
                if (_channels.TryGetValue(capability, out var channels) && !channels.Contains(defaultChannel, StringComparer.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"{consumer} is pinned to the default channel '{defaultChannel}', but {capability.Name} has no driver there. Drivers: {string.Join(", ", channels)}.");
                }
            }
        }
    }
}
