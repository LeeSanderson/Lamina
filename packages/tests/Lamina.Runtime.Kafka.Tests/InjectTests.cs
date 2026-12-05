using System.Diagnostics;
using System.Text;
using Confluent.Kafka;
using OpenTelemetry;

namespace Lamina.Runtime.Kafka.Tests;

[Collection(typeof(RuntimeStateCollection))]
public sealed class InjectTests
{
    [Fact]
    public async Task InjectWritesOnlyABaggageHeaderWithTheCurrentTestId()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        using var activity = new Activity("handler").Start();
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "t 1", ["other"] = "x" });

        var headers = new Headers { { "event-type", Encoding.UTF8.GetBytes("OrderCompleted") } }.InjectLaminaContext();

        headers.Select(h => (h.Key, Encoding.UTF8.GetString(h.GetValueBytes())))
            .ShouldBe([("event-type", "OrderCompleted"), ("baggage", "lamina.test=t%201")]);
    }

    [Fact]
    public async Task AnInjectedContextIsRestoredOnTheFarSide()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "t-2" });
        var headers = new Headers().InjectLaminaContext();
        Baggage.Current = default;

        using (headers.RestoreLaminaContext())
        {
            LaminaTestContext.Capture().TestId.ShouldBe("t-2");
        }
    }

    [Fact]
    public async Task InjectWritesNothingWhenThereIsNoContext()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = default;

        new Headers().InjectLaminaContext().ShouldBeEmpty();
    }

    [Fact]
    public void InjectWritesNothingWhenTheRuntimeIsDisabled()
    {
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "t-3" });

        new Headers().InjectLaminaContext().ShouldBeEmpty();
    }
}
