using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry;

namespace Lamina.Runtime.Tests;

[Collection(typeof(RuntimeStateCollection))]
public sealed class ContextCarryTests
{
    [Fact]
    public async Task CaptureTakesTheTestIdFromBaggage()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "t-1", ["other"] = "x" });

        var snapshot = LaminaTestContext.Capture();

        snapshot.TestId.ShouldBe("t-1");
        snapshot.IsEmpty.ShouldBeFalse();
    }

    [Fact]
    public async Task CaptureTakesTheTestIdFromTheActivityWhenBaggageDoesNotHaveIt()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = default;
        using var activity = new Activity("request").Start();
        activity.SetBaggage("lamina.test", "t-2");

        LaminaTestContext.Capture().TestId.ShouldBe("t-2");
    }

    [Fact]
    public async Task CaptureIsEmptyWhenThereIsNoContext()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = default;

        var snapshot = LaminaTestContext.Capture();

        snapshot.IsEmpty.ShouldBeTrue();
        snapshot.TestId.ShouldBeNull();
    }

    [Fact]
    public void CaptureIsEmptyWhenTheRuntimeIsDisabled()
    {
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "t-1" });

        LaminaTestContext.Capture().IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public async Task CaptureIsEmptyOnceTheRuntimesHostHasStopped()
    {
        var host = await RuntimeHost.StartEnabledAsync();
        await host.DisposeAsync();
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "t-1" });

        LaminaTestContext.Capture().IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public async Task RestoreSetsBaggageAndTheCurrentActivity()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = default;
        using var activity = new Activity("worker").Start();

        using (TestContextSnapshot.FromBaggage("lamina.test=t-3").Restore())
        {
            Baggage.Current.GetBaggage("lamina.test").ShouldBe("t-3");
            activity.GetBaggageItem("lamina.test").ShouldBe("t-3");
            LaminaTestContext.Capture().TestId.ShouldBe("t-3");
        }
    }

    [Fact]
    public async Task DisposingTheRestorePutsBackThePreviousContext()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "before", ["other"] = "x" });
        using var activity = new Activity("worker").Start();
        activity.SetBaggage("lamina.test", "before");

        TestContextSnapshot.FromBaggage("lamina.test=t-4").Restore().Dispose();

        Baggage.Current.GetBaggage("lamina.test").ShouldBe("before");
        Baggage.Current.GetBaggage("other").ShouldBe("x");
        activity.GetBaggageItem("lamina.test").ShouldBe("before");
    }

    [Fact]
    public async Task DisposingTheRestoreClearsAContextThatWasNotThereBefore()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = default;
        using var activity = new Activity("worker").Start();

        TestContextSnapshot.FromBaggage("lamina.test=t-5").Restore().Dispose();

        Baggage.Current.GetBaggage("lamina.test").ShouldBeNull();
        activity.GetBaggageItem("lamina.test").ShouldBeNull();
    }

    [Fact]
    public async Task RestoreOpensATestIdLogScopeUntilDisposed()
    {
        var logs = new CapturingLoggerProvider();
        await using var host = await RuntimeHost.StartEnabledAsync(logs);
        var logger = host.Services.GetRequiredService<ILogger<ContextCarryTests>>();

        using (TestContextSnapshot.FromBaggage("lamina.test=t-6").Restore())
        {
            logger.LogInformation("inside");
        }

        logger.LogInformation("outside");

        logs.Entries.Where(entry => entry.Message is "inside" or "outside").ShouldBe([("inside", "t-6"), ("outside", null)]);
    }

    [Fact]
    public async Task RestoringAnEmptySnapshotChangesNothing()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "before" });

        using (TestContextSnapshot.Empty.Restore())
        {
            Baggage.Current.GetBaggage("lamina.test").ShouldBe("before");
        }
    }

    [Fact]
    public void RestoreDoesNothingWhenTheRuntimeIsDisabled()
    {
        Baggage.Current = default;

        using (TestContextSnapshot.FromBaggage("lamina.test=t-7").Restore())
        {
            Baggage.Current.GetBaggage("lamina.test").ShouldBeNull();
        }
    }

    [Fact]
    public async Task ASnapshotRoundTripsAsAW3CBaggageString()
    {
        await using var host = await RuntimeHost.StartEnabledAsync();
        Baggage.Current = Baggage.Create(new Dictionary<string, string>(StringComparer.Ordinal) { ["lamina.test"] = "t 8,=;%", ["other"] = "x" });

        var stored = LaminaTestContext.Capture().ToBaggage();

        stored.ShouldBe("lamina.test=t%208%2C%3D%3B%25");
        TestContextSnapshot.FromBaggage(stored).TestId.ShouldBe("t 8,=;%");
    }

    [Theory]
    [InlineData("lamina.test=t-9")]
    [InlineData(" other = x , lamina.test = t-9 ")]
    public void ASnapshotIsReadFromAnyValidSpellingOfBaggage(string baggage) =>
        TestContextSnapshot.FromBaggage(baggage).TestId.ShouldBe("t-9");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("other=x")]
    public void BaggageWithNoTestIdIsAnEmptySnapshot(string? baggage)
    {
        var snapshot = TestContextSnapshot.FromBaggage(baggage);

        snapshot.IsEmpty.ShouldBeTrue();
        snapshot.ToBaggage().ShouldBe(string.Empty);
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider? _scopes;

        public List<(string Message, string? TestId)> Entries { get; } = [];

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(this);

        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(CapturingLoggerProvider provider) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => provider._scopes?.Push(state);

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                string? testId = null;
                provider._scopes?.ForEachScope(
                    (scope, _) =>
                    {
                        if (scope is IEnumerable<KeyValuePair<string, object?>> values && values.FirstOrDefault(v => v.Key == "TestId").Value is string id)
                        {
                            testId = id;
                        }
                    },
                    state);
                provider.Entries.Add((formatter(state, exception), testId));
            }
        }
    }
}
