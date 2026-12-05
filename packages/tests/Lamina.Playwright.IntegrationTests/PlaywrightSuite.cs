namespace Lamina.Playwright.IntegrationTests;

internal sealed class PlaywrightSuite(TestPageSut testPage, Action<LaminaBuilder> configure) : LaminaSuite
{
    public static async Task<(LaminaRun Run, TestPageSut Sut)> StartAsync() => await StartAsync(_ => { });

    public static async Task<(LaminaRun Run, TestPageSut Sut)> StartAsync(Action<LaminaBuilder> configure)
    {
        var sut = new TestPageSut();
        var run = await new PlaywrightSuite(sut, configure).StartAsync(TestContext.Current.CancellationToken);
        return (run, sut);
    }

    protected override void Configure(LaminaBuilder builder)
    {
        builder
            .UseSut(sut => sut.AddProvider("test-page", _ => testPage))
            .AddChannel("web", isDefault: true)
            .AddPlaywright();
        configure(builder);
    }
}
