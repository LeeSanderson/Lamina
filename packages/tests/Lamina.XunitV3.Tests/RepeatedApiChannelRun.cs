namespace Lamina.XunitV3.Tests;

// A copy of the samples whose appsettings.local.json sets Lamina:Repeat to 3, run with the filter Channel=api.
public sealed class RepeatedApiChannelRun() : SamplesRun(filters => filters.AddIncludedTraitFilter("Channel", "api"))
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"lamina-repeat-{Guid.NewGuid():N}");

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // The runner may still hold a file open; the temp folder is left for the OS to clean.
        }
    }

    protected override string PrepareAssembly() => CopySamples(_folder, """{ "Lamina": { "Repeat": 3 } }""");
}
