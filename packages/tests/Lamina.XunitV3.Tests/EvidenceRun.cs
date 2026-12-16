using System.Text.Json;

namespace Lamina.XunitV3.Tests;

public sealed class EvidenceRun() : SamplesRun(filters => filters.AddIncludedClassFilter("Lamina.XunitV3.Tests.Samples.EvidenceSpecs"))
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"lamina-evidence-{Guid.NewGuid():N}");

    public string EvidencePath => Path.Combine(_folder, "evidence");

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        DeleteCopy(_folder);
    }

    protected override string PrepareAssembly() =>
        CopySamples(_folder, JsonSerializer.Serialize(new { Lamina = new { Evidence = new { Path = EvidencePath } } }));
}
