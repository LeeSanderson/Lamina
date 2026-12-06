using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Lamina.Analyzers;

/// <summary>
/// LAM003: a public member of a <c>LaminaDsl</c> subclass exposes a capability or an infrastructure type.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DslSurfaceAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rules.DslSurface];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (LaminaLayer.Of(start.Options) != Layer.Dsl
                || DslSurface.For(start.Compilation, start.CancellationToken) is not { } surface)
            {
                return;
            }

            start.RegisterSymbolAction(
                symbol =>
                {
                    if (surface.IsChecked(symbol.Symbol) && surface.FirstCapabilityOrInfrastructureTypeIn(symbol.Symbol) is { } exposed)
                    {
                        symbol.ReportDiagnostic(Diagnostic.Create(
                            Rules.DslSurface,
                            symbol.Symbol.Locations.FirstOrDefault(),
                            symbol.Symbol.Name,
                            exposed.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
                    }
                },
                SymbolKind.Method,
                SymbolKind.Property,
                SymbolKind.Field,
                SymbolKind.Event);
        });
    }
}
