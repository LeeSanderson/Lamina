using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lamina;

internal static class RunServices
{
    internal static void Add(IServiceCollection services, IConfiguration configuration, SutAccessor accessor, ChannelSet channels, IEnumerable<Type> capabilities)
    {
        services.AddSingleton(_ => configuration);
        services.AddSingleton(accessor);
        services.AddSingleton(channels);
        services.AddSingleton(new ChannelDrivers(capabilities.ToHashSet(), channels.Default));
        services.AddSingleton<ISystemUnderTest>(sp => new BorrowedSut(sp.GetRequiredService<SutAccessor>().Sut));
        services.AddScoped<SpecScopeHolder>();
        services.AddScoped(sp => sp.GetRequiredService<SpecScopeHolder>().Scope);
        services.TryAddSingleton(TimeProvider.System);
        var multiplier = TimeoutMultiplier.Read(configuration);
        services.AddScoped(sp => new Eventually(sp.GetRequiredService<SpecScope>(), sp.GetRequiredService<TimeProvider>(), multiplier));
    }
}
