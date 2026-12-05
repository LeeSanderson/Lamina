using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Lamina.Runtime;

/// <summary>
/// Adds the Lamina runtime to a service of the system under test.
/// </summary>
public static class LaminaRuntimeExtensions
{
    private const string EnabledKey = "Lamina:Runtime:Enabled";
    private const string SecretKey = "Lamina:Runtime:Secret";

    /// <summary>
    /// Adds the Lamina runtime, which does nothing unless <c>Lamina:Runtime:Enabled</c> is <c>true</c>. When it is enabled, this
    /// throws in the Production environment, or when <c>Lamina:Runtime:Secret</c> isn't set; there's no override. Call it after
    /// the service defaults.
    /// </summary>
    public static TBuilder AddLaminaRuntime<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (!bool.TryParse(builder.Configuration[EnabledKey], out var enabled) || !enabled)
        {
            return builder;
        }

        if (builder.Environment.IsProduction())
        {
            throw new InvalidOperationException(
                $"{EnabledKey} is true, but the environment is Production. The Lamina runtime never runs in Production; " +
                $"remove {EnabledKey} from this environment's configuration.");
        }

        var secret = builder.Configuration[SecretKey];
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                $"{EnabledKey} is true, but {SecretKey} is not set. Set it to the secret the suite sends in the Lamina-Secret header.");
        }

        builder.Services.TryAddSingleton(new LaminaRuntimeSettings(secret));
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, LaminaRuntimeActivator>());
        return builder;
    }
}
