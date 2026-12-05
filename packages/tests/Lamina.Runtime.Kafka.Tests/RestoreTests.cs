using System.Diagnostics;
using System.Text;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry;

namespace Lamina.Runtime.Kafka.Tests;

[Collection(typeof(RuntimeStateCollection))]
public sealed class RestoreTests
{
    [Fact]
    public async Task RestoreMakesTheMessagesTestIdCurrentInBothBaggageStores()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = default;
        var headers = Headers(("baggage", "lamina.test=t-1"));

        using (headers.RestoreLaminaContext())
        {
            Baggage.Current.GetBaggage("lamina.test").ShouldBe("t-1");
            LaminaTestContext.Capture().TestId.ShouldBe("t-1");
        }
    }

    [Fact]
    public async Task RepeatedBaggageHeadersAreJoined()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        var headers = Headers(("baggage", "other=x"), ("baggage", " lamina.test = t-2 "));

        using (headers.RestoreLaminaContext())
        {
            LaminaTestContext.Capture().TestId.ShouldBe("t-2");
        }
    }

    [Fact]
    public async Task NothingLeaksIntoTheNextMessage()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = default;

        using (Headers(("baggage", "lamina.test=t-3")).RestoreLaminaContext())
        {
            LaminaTestContext.Capture().TestId.ShouldBe("t-3");
        }

        using (Headers(("event-type", "OrderCompleted")).RestoreLaminaContext())
        {
            LaminaTestContext.Capture().IsEmpty.ShouldBeTrue();
            Baggage.Current.GetBaggage("lamina.test").ShouldBeNull();
        }

        Baggage.Current.GetBaggage("lamina.test").ShouldBeNull();
    }

    [Fact]
    public async Task AMessageWithNoTestIdDoesNotInheritTheConsumersAmbientContext()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "ambient" });

        using (Headers(("event-type", "OrderCompleted")).RestoreLaminaContext())
        {
            LaminaTestContext.Capture().IsEmpty.ShouldBeTrue();
        }

        Baggage.Current.GetBaggage("lamina.test").ShouldBe("ambient");
    }

    [Fact]
    public async Task RestoreOpensATestIdLogScopeOnlyForAMessageWithATestId()
    {
        var logs = new CapturingLoggerProvider();
        await using var host = await RuntimeHost.StartEnabledAsync(logs);
        var logger = host.Services.GetRequiredService<ILogger<RestoreTests>>();

        using (Headers(("baggage", "lamina.test=t-4")).RestoreLaminaContext())
        {
            logger.LogInformation("correlated");
        }

        using (Headers(("event-type", "OrderCompleted")).RestoreLaminaContext())
        {
            logger.LogInformation("uncorrelated");
        }

        logs.Entries
            .Where(entry => entry.Message is "correlated" or "uncorrelated")
            .Select(entry => $"{entry.Message}: {string.Join(", ", entry.Scopes)}")
            .ShouldBe(["correlated: TestId:t-4", "uncorrelated: "]);
    }

    [Fact]
    public async Task RestoreStartsAnActivityParentedFromTraceparent()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        using var listener = ListenToLaminaRuntime();
        var headers = Headers(("traceparent", "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01"), ("baggage", "lamina.test=t-5"));

        using (headers.RestoreLaminaContext())
        {
            var activity = Activity.Current.ShouldNotBeNull();
            activity.Source.Name.ShouldBe("Lamina.Runtime");
            activity.TraceId.ToString().ShouldBe("0af7651916cd43dd8448eb211c80319c");
            activity.ParentSpanId.ToString().ShouldBe("b7ad6b7169203331");
            activity.GetBaggageItem("lamina.test").ShouldBe("t-5");
            Baggage.Current.GetBaggage("lamina.test").ShouldBe("t-5");
        }

        Activity.Current.ShouldBeNull();
    }

    [Fact]
    public async Task RestoreStartsARootActivityWhenThereIsNoTraceparent()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        using var listener = ListenToLaminaRuntime();
        using var outer = new Activity("consumer-loop").Start();

        using (Headers(("baggage", "lamina.test=t-6")).RestoreLaminaContext())
        {
            var activity = Activity.Current.ShouldNotBeNull();
            activity.ShouldNotBeSameAs(outer);
            activity.Parent.ShouldBeNull();
            activity.ParentSpanId.ShouldBe(default);
        }

        Activity.Current.ShouldBeSameAs(outer);
    }

    [Fact]
    public async Task RestoreSetsBaggageEvenWhenNothingListensForTheActivity()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = default;

        using (Headers(("traceparent", "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01"), ("baggage", "lamina.test=t-7")).RestoreLaminaContext())
        {
            Baggage.Current.GetBaggage("lamina.test").ShouldBe("t-7");
        }
    }

    [Fact]
    public void RestoreDoesNothingWhenTheRuntimeIsDisabled()
    {
        Baggage.Current = default;
        using var listener = ListenToLaminaRuntime();

        using (Headers(("baggage", "lamina.test=t-8")).RestoreLaminaContext())
        {
            Baggage.Current.GetBaggage("lamina.test").ShouldBeNull();
            Activity.Current.ShouldBeNull();
        }
    }

    private static ActivityListener ListenToLaminaRuntime()
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Lamina.Runtime",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    private static Headers Headers(params (string Key, string Value)[] entries)
    {
        var result = new Headers();
        foreach (var (key, value) in entries)
        {
            result.Add(key, Encoding.UTF8.GetBytes(value));
        }

        return result;
    }
}
