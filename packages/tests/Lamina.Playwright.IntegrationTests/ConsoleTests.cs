using System.Diagnostics.CodeAnalysis;

namespace Lamina.Playwright.IntegrationTests;

[Collection(typeof(BrowserCollection))]
public sealed class ConsoleTests
{
    private static readonly TimeSpan HoldStandardError = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan LaunchLimit = TimeSpan.FromSeconds(60);

    // Starting Playwright sets Console.OutputEncoding wherever Console.WindowHeight doesn't throw, as on Linux without a
    // terminal. Unguarded, that setter deadlocks against a thread that is writing to standard error, such as the console
    // logger's: a whole Aspire suite run hung on it. This holds standard error's writer lock across the launch, as a writer
    // mid-line does, then writes.
    [Fact]
    [SuppressMessage("Reliability", "CA2002:Do not lock on objects with weak identity", Justification = "Console.Error's synchronized writer locks on itself; holding that lock is the condition under test.")]
    public async Task TheBrowserLaunchesWhileAnotherThreadIsWritingToStandardError()
    {
        var (run, _) = await PlaywrightSuite.StartAsync();
        await using var _ = run;
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var sessions = scope.Services.GetRequiredService<BrowserSessions>();
        using var holding = new ManualResetEventSlim();
        using var never = new ManualResetEventSlim();
        var writer = new Thread(() =>
        {
            lock (Console.Error)
            {
                holding.Set();
                never.Wait(HoldStandardError);
                Console.Error.WriteLine("standard error, written while the browser launched");
            }
        })
        {
            IsBackground = true,
        };
        writer.Start();
        holding.Wait(TestContext.Current.CancellationToken);

        var page = await Task.Run(() => sessions.OpenAsync("web", "alice"), TestContext.Current.CancellationToken)
            .WaitAsync(LaunchLimit, TestContext.Current.CancellationToken);

        writer.Join(LaunchLimit).ShouldBeTrue("the thread writing to standard error is stuck");
        page.ShouldNotBeNull();
    }
}
