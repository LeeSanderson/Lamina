namespace Lamina.Analyzers.Tests;

public sealed class SleepTests
{
    [Fact]
    public Task ThreadSleepInASpecIsAnError() =>
        new AnalyzerRun<SleepAnalyzer>("Spec", """
            using System.Threading;

            class CheckoutSpecs
            {
                void Waits() => {|LAM002:Thread.Sleep(100)|};
            }
            """).RunAsync();

    [Fact]
    public Task EveryTaskDelayOverloadIsCaughtInADsl() =>
        new AnalyzerRun<SleepAnalyzer>("Dsl", """
            using System;
            using System.Threading;
            using System.Threading.Tasks;

            class ShoppingDsl
            {
                async Task Waits(CancellationToken token)
                {
                    await {|LAM002:Task.Delay(100)|};
                    await {|LAM002:Task.Delay(TimeSpan.FromSeconds(1), token)|};
                    await {|LAM002:Task.Delay(TimeSpan.FromSeconds(1), TimeProvider.System)|};
                }
            }
            """).RunAsync();

    [Fact]
    public Task ADelayPassedAsAMethodGroupIsCaughtInADriver() =>
        new AnalyzerRun<SleepAnalyzer>("Driver", """
            using System;
            using System.Threading.Tasks;

            class ApiDriver
            {
                Func<int, Task> wait = {|LAM002:Task.Delay|};
            }
            """).RunAsync();

    [Fact]
    public Task PlaywrightsWaitForTimeoutIsCaughtInADriver() =>
        new AnalyzerRun<SleepAnalyzer>(
            "Driver",
            """
            using System.Threading.Tasks;
            using Microsoft.Playwright;

            class WebDriver(IPage page)
            {
                Task Waits() => {|LAM002:page.WaitForTimeoutAsync(500)|};
            }
            """,
            Stubs.Playwright).RunAsync();

    [Fact]
    public Task AProjectWithNoLayerMayWait() =>
        new AnalyzerRun<SleepAnalyzer>(null, """
            using System.Threading.Tasks;

            class Eventually
            {
                Task Poll() => Task.Delay(100);
            }
            """).RunAsync();

    [Fact]
    public Task AnUnknownLayerGetsNoLayerRules() =>
        new AnalyzerRun<SleepAnalyzer>("Specs", """
            using System.Threading;

            class CheckoutSpecs
            {
                void Waits() => Thread.Sleep(100);
            }
            """).RunAsync();

    [Fact]
    public Task TheLayerIsMatchedWhateverItsCase() =>
        new AnalyzerRun<SleepAnalyzer>("dsl", """
            using System.Threading;

            class ShoppingDsl
            {
                void Waits() => {|LAM002:Thread.Sleep(100)|};
            }
            """).RunAsync();
}
