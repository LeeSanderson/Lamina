using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Lamina.Analyzers;

/// <summary>
/// LAM004: a wall-clock read in any project that references <c>Lamina.Runtime</c>, whatever its layer.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class WallClockAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rules.WallClock];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (!ReferencesLaminaRuntime(start.Compilation))
            {
                return;
            }

            var clocks = WallClocks(start.Compilation);
            start.RegisterOperationAction(
                operation =>
                {
                    if (operation.Operation is IPropertyReferenceOperation reference && clocks.Contains(reference.Property))
                    {
                        operation.ReportDiagnostic(Diagnostic.Create(
                            Rules.WallClock,
                            reference.Syntax.GetLocation(),
                            $"{reference.Property.ContainingType.Name}.{reference.Property.Name}"));
                    }
                },
                OperationKind.PropertyReference);
        });
    }

    private static bool ReferencesLaminaRuntime(Compilation compilation) =>
        compilation.ReferencedAssemblyNames.Any(assembly => string.Equals(assembly.Name, "Lamina.Runtime", StringComparison.Ordinal));

    private static ImmutableHashSet<IPropertySymbol> WallClocks(Compilation compilation) =>
        new[]
        {
            (Type: "System.DateTime", Property: "Now"),
            (Type: "System.DateTime", Property: "UtcNow"),
            (Type: "System.DateTime", Property: "Today"),
            (Type: "System.DateTimeOffset", Property: "Now"),
            (Type: "System.DateTimeOffset", Property: "UtcNow"),
        }
        .SelectMany(clock => compilation.GetTypeByMetadataName(clock.Type)?.GetMembers(clock.Property).OfType<IPropertySymbol>()
            ?? [])
        .ToImmutableHashSet<IPropertySymbol>(SymbolEqualityComparer.Default);
}
