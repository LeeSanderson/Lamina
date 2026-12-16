namespace Lamina.XunitV3.Tests;

public sealed class RepeatedApiChannelRun() : SamplesRun(filters => filters.AddIncludedTraitFilter("Channel", "api"))
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"lamina-repeat-{Guid.NewGuid():N}");

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        DeleteCopy(_folder);
    }

    protected override string PrepareAssembly() => CopySamples(_folder, """{ "Lamina": { "Repeat": 3 } }""");
}
