using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Lamina.Analyzers;

/// <summary>
/// LAM002: <c>Thread.Sleep</c>, any <c>Task.Delay</c> overload or Playwright's <c>WaitForTimeoutAsync</c> in a layer project.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SleepAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rules.Sleep];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (LaminaLayer.Of(start.Options) is Layer.None or Layer.Unknown)
            {
                return;
            }

            var waits = FixedWaits(start.Compilation);
            if (waits.IsEmpty)
            {
                return;
            }

            start.RegisterOperationAction(
                operation =>
                {
                    var method = operation.Operation switch
                    {
                        IInvocationOperation invocation => invocation.TargetMethod,
                        IMethodReferenceOperation reference => reference.Method,
                        _ => null,
                    };
                    if (method is not null && waits.Contains(method.OriginalDefinition))
                    {
                        operation.ReportDiagnostic(Diagnostic.Create(
                            Rules.Sleep,
                            operation.Operation.Syntax.GetLocation(),
                            $"{method.ContainingType.Name}.{method.Name}"));
                    }
                },
                OperationKind.Invocation,
                OperationKind.MethodReference);
        });
    }

    private static ImmutableHashSet<IMethodSymbol> FixedWaits(Compilation compilation) =>
        new[]
        {
            (Type: "System.Threading.Thread", Method: "Sleep"),
            (Type: "System.Threading.Tasks.Task", Method: "Delay"),
            (Type: "Microsoft.Playwright.IPage", Method: "WaitForTimeoutAsync"),
            (Type: "Microsoft.Playwright.IFrame", Method: "WaitForTimeoutAsync"),
        }
        .SelectMany(wait => compilation.GetTypeByMetadataName(wait.Type)?.GetMembers(wait.Method).OfType<IMethodSymbol>()
            ?? Enumerable.Empty<IMethodSymbol>())
        .ToImmutableHashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
}
