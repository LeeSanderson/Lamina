namespace Lamina.Drivers.Playwright.Tests;

internal sealed class PlaywrightSuite(FakeBrowser browser, Action<LaminaBuilder> configure) : LaminaSuite
{
    public static Task<LaminaRun> StartAsync(FakeBrowser browser) => StartAsync(browser, _ => { });

    public static Task<LaminaRun> StartAsync(FakeBrowser browser, Action<LaminaBuilder> configure) =>
        new PlaywrightSuite(browser, configure).StartAsync(TestContext.Current.CancellationToken);

    protected override void Configure(LaminaBuilder builder)
    {
        builder
            .UseSut(sut => sut.AddProvider("fake", _ => new FakeSut()))
            .AddChannel("web", isDefault: true)
            .AddPlaywright()
            .Services.AddSingleton<IBrowserLauncher>(browser);
        configure(builder);
    }
}

internal sealed class FakeSut : ISystemUnderTest, ISutProvider
{
    public IReadOnlyDictionary<string, string> Metadata { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

    public Uri Endpoint(string name) => new($"http://{name}.test:8080/");

    public Task<ISystemUnderTest> StartAsync(CancellationToken ct) => Task.FromResult<ISystemUnderTest>(this);

    public Task WaitUntilReadyAsync(CancellationToken ct) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
