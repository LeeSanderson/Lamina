namespace Lamina.Analyzers.Tests;

public sealed class WallClockTests
{
    [Fact]
    public Task EveryWallClockReadIsAWarningInAProjectUsingTheRuntime() =>
        new AnalyzerRun<WallClockAnalyzer>(null, """
            using System;

            class OrderBook
            {
                void Stamps()
                {
                    var now = {|LAM004:DateTime.Now|};
                    var utcNow = {|LAM004:DateTime.UtcNow|};
                    var today = {|LAM004:DateTime.Today|};
                    var offsetNow = {|LAM004:DateTimeOffset.Now|};
                    var offsetUtcNow = {|LAM004:DateTimeOffset.UtcNow|};
                }
            }
            """).ReferencingLaminaRuntime().RunAsync();

    [Fact]
    public Task RegisteringTheSystemTimeProviderIsTheRightPattern() =>
        new AnalyzerRun<WallClockAnalyzer>(null, """
            using System;

            class OrderBook(TimeProvider time)
            {
                static TimeProvider Default => TimeProvider.System;

                DateTimeOffset Stamp() => time.GetUtcNow();
            }
            """).ReferencingLaminaRuntime().RunAsync();

    [Fact]
    public Task AProjectWithoutTheRuntimeMayReadTheWallClock() =>
        new AnalyzerRun<WallClockAnalyzer>("Spec", """
            using System;

            class CheckoutSpecs
            {
                DateTime Now => DateTime.UtcNow;
            }
            """).RunAsync();
}
