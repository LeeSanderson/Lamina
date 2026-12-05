using System.Text.Json;

namespace Lamina.XunitV3.Tests;

// A copy of the samples whose appsettings.local.json points Lamina:Evidence:Path at a temp folder, running only EvidenceSpecs.
public sealed class EvidenceRun() : SamplesRun(filters => filters.AddIncludedClassFilter("Lamina.XunitV3.Tests.Samples.EvidenceSpecs"))
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"lamina-evidence-{Guid.NewGuid():N}");

    public string EvidencePath => Path.Combine(_folder, "evidence");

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

    protected override string PrepareAssembly() =>
        CopySamples(_folder, JsonSerializer.Serialize(new { Lamina = new { Evidence = new { Path = EvidencePath } } }));
}
