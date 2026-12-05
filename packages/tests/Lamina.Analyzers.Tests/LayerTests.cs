using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace Lamina.Analyzers.Tests;

public sealed class LayerTests
{
    private const string AnyCode = "class CheckoutSpecs { }";

    [Fact]
    public Task AnUnknownLayerIsAWarning()
    {
        var run = new AnalyzerRun<LayerAnalyzer>("Specs", AnyCode)
        {
            // The warning belongs to the project, not to a file, so marking the file as generated doesn't hide it.
            TestBehaviors = TestBehaviors.SkipGeneratedCodeCheck,
        };
        run.ExpectedDiagnostics.Add(new DiagnosticResult("LAM000", DiagnosticSeverity.Warning).WithArguments("Specs"));
        return run.RunAsync();
    }

    [Theory]
    [InlineData("Spec")]
    [InlineData("Dsl")]
    [InlineData("Driver")]
    [InlineData("driver")]
    [InlineData(null)]
    public Task AKnownLayerOrNoneIsFine(string? layer) =>
        new AnalyzerRun<LayerAnalyzer>(layer, AnyCode).RunAsync();
}
