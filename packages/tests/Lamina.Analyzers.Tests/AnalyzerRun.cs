using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Lamina.Analyzers.Tests;

internal sealed class AnalyzerRun<TAnalyzer> : CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
    where TAnalyzer : DiagnosticAnalyzer, new()
{
    public AnalyzerRun(string? layer, params string[] sources)
    {
        ReferenceAssemblies = ReferenceAssemblies.Net.Net100;
        foreach (var source in sources)
        {
            TestState.Sources.Add(source);
        }

        if (layer is not null)
        {
            TestState.AnalyzerConfigFiles.Add(("/.globalconfig", $"is_global = true\nbuild_property.LaminaLayer = {layer}\n"));
        }
    }

    public AnalyzerRun<TAnalyzer> ReferencingLaminaRuntime()
    {
        var runtime = CSharpCompilation.Create(
            "Lamina.Runtime",
            [CSharpSyntaxTree.ParseText("namespace Lamina.Runtime { public static class Marker { } }", cancellationToken: TestContext.Current.CancellationToken)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var image = new MemoryStream();
        runtime.Emit(image, cancellationToken: TestContext.Current.CancellationToken);
        TestState.AdditionalReferences.Add(MetadataReference.CreateFromImage(image.ToArray()));
        return this;
    }

    public Task RunAsync() => RunAsync(TestContext.Current.CancellationToken);
}
