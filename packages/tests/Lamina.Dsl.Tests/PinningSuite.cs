namespace Lamina.Dsl.Tests;

internal sealed class PinningSuite(Action<LaminaBuilder> drivers) : LaminaSuite
{
    public NoSut Sut { get; } = new();

    public static Task<LaminaRun> StartAsync(Action<LaminaBuilder> drivers) =>
        new PinningSuite(drivers).StartAsync(TestContext.Current.CancellationToken);

    protected override void Configure(LaminaBuilder builder)
    {
        builder
            .UseSut(sut => sut.AddProvider("fake", _ => Sut))
            .AddChannel("api", isDefault: true)
            .AddChannel("web")
            .AddDslsFromAssemblyOf<StockroomDsl>()
            .Services.AddSingleton<ICatalogue, InMemoryCatalogue>();
        drivers(builder);
    }
}
