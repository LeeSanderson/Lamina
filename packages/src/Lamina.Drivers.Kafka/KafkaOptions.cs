using System.Text.Json;

namespace Lamina.Drivers.Kafka;

/// <summary>
/// The Kafka driver's settings: the topics it probes, its JSON options and the <c>occurred-at</c> header name.
/// </summary>
public sealed class KafkaOptions
{
    private readonly List<string> _probed = [];

    /// <summary>
    /// Gets or sets the System.Text.Json options that <see cref="SutKafka"/> serialises and deserialises with. The default is
    /// <see cref="JsonSerializerDefaults.Web"/>, respecting nullable annotations and required constructor parameters.
    /// </summary>
    public JsonSerializerOptions Json { get; set; } = new(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true };

    /// <summary>
    /// Gets or sets the header that <see cref="SutKafka.PublishAsync(string, string?, ReadOnlyMemory{byte}, IReadOnlyDictionary{string, string}?, DateTimeOffset?)"/>'s
    /// <c>at:</c> sets. The default is <c>occurred-at</c>.
    /// </summary>
    public string OccurredAtHeader { get; set; } = "occurred-at";

    internal IReadOnlyList<string> ProbedTopics => _probed;

    /// <summary>
    /// Declares topics the SUT writes, for <see cref="SutKafka"/>'s <c>ExpectAsync</c>. The probe reads them from their end offsets at
    /// run start, and a declared topic that doesn't exist fails the run at start. The suite can't publish to them.
    /// </summary>
    public KafkaOptions Probe(params string[] topics)
    {
        ArgumentNullException.ThrowIfNull(topics);
        foreach (var topic in topics)
        {
            ArgumentException.ThrowIfNullOrEmpty(topic);
            if (!_probed.Contains(topic, StringComparer.Ordinal))
            {
                _probed.Add(topic);
            }
        }

        return this;
    }
}
