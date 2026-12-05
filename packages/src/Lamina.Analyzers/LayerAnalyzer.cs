using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Lamina.Analyzers;

/// <summary>
/// LAM000: <c>LaminaLayer</c> is set to something other than <c>Spec</c>, <c>Dsl</c> or <c>Driver</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LayerAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rules.UnknownLayer];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationAction(compilation =>
        {
            if (LaminaLayer.Of(compilation.Options) == Layer.Unknown)
            {
                compilation.ReportDiagnostic(Diagnostic.Create(Rules.UnknownLayer, Location.None, LaminaLayer.RawValue(compilation.Options)));
            }
        });
    }
}
