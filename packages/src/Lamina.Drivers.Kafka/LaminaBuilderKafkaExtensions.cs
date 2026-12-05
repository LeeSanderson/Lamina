using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Drivers.Kafka;

/// <summary>
/// Registers the Kafka driver: one probe consumer and one producer per run, and a scoped <see cref="SutKafka"/> per spec.
/// </summary>
public static class LaminaBuilderKafkaExtensions
{
    /// <summary>
    /// Registers the Kafka driver against the SUT connection string <paramref name="connectionName"/>, probing no topics.
    /// </summary>
    public static LaminaBuilder AddKafka(this LaminaBuilder builder, string connectionName) => builder.AddKafka(connectionName, _ => { });

    /// <summary>
    /// Registers the Kafka driver against the SUT connection string <paramref name="connectionName"/>, such as <c>kafka</c>,
    /// and requires the SUT to have it. <paramref name="configure"/> declares the probed topics, as
    /// <c>k => k.Probe("folio.commerce.orders")</c>, and can set the JSON options and the <c>occurred-at</c> header name.
    /// Get the spec's <see cref="SutKafka"/> from its services.
    /// </summary>
    public static LaminaBuilder AddKafka(this LaminaBuilder builder, string connectionName, Action<KafkaOptions> configure)
    {
        builder.AddKafkaProbe(connectionName, configure);
        builder.Services.AddSingleton(sp => new KafkaConnection(
            connectionName,
            sp.GetRequiredService<KafkaProbe>(),
            TimeoutMultiplier.Read(sp.GetRequiredService<IConfiguration>())));
        builder.Services.AddSingleton<IRunStartHook>(sp => sp.GetRequiredService<KafkaConnection>());
        return builder;
    }

    // Everything but the broker connection, so tests can feed the probe's buffer without a broker.
    internal static LaminaBuilder AddKafkaProbe(this LaminaBuilder builder, string connectionName, Action<KafkaOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(connectionName);
        ArgumentNullException.ThrowIfNull(configure);
        if (builder.Services.Any(service => service.ServiceType == typeof(KafkaOptions)))
        {
            throw new InvalidOperationException("AddKafka is already called: a suite probes and publishes through one Kafka connection.");
        }

        var options = new KafkaOptions();
        configure(options);
        builder.RequireConnectionString(connectionName);
        builder.Services.AddSingleton(options);
        builder.Services.AddSingleton(new KafkaProbe(options.ProbedTopics));
        builder.Services.AddScoped(sp => new SutKafka(
            connectionName,
            sp.GetRequiredService<SpecScope>(),
            sp.GetRequiredService<Eventually>(),
            options,
            sp.GetRequiredService<KafkaProbe>(),
            sp.GetService<KafkaConnection>()));
        return builder;
    }
}
