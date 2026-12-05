using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Lamina.Analyzers;

/// <summary>
/// LAM001: Spec or Dsl code uses a type or member from an infrastructure namespace. Every name in the code is checked,
/// so declarations count as uses, but <c>using</c> directives never do: the SDK's implicit usings include
/// <c>System.Net.Http</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class InfrastructureAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rules.Infrastructure];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var layer = LaminaLayer.Of(start.Options);
            if (layer is not (Layer.Spec or Layer.Dsl))
            {
                return;
            }

            var exemptions = new Exemptions(layer, start.Compilation, start.CancellationToken);
            start.RegisterSyntaxNodeAction(
                node => Analyze(node, layer, exemptions),
                SyntaxKind.IdentifierName,
                SyntaxKind.GenericName);
        });
    }

    private static void Analyze(SyntaxNodeAnalysisContext context, Layer layer, Exemptions exemptions)
    {
        if (context.Node is not SimpleNameSyntax name || IsNotAUse(name))
        {
            return;
        }

        var symbol = context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol;
        if (symbol is null || TypeUsedBy(symbol) is not { } type || InfrastructureNamespaces.Of(type) is not { } listed
            || exemptions.Apply(name, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rules.Infrastructure, name.GetLocation(), symbol.Name, listed, layer));
    }

    private static bool IsNotAUse(SimpleNameSyntax name) =>
        name.IsVar || name.FirstAncestorOrSelf<UsingDirectiveSyntax>() is not null;

    private static ITypeSymbol? TypeUsedBy(ISymbol symbol) =>
        symbol switch
        {
            ITypeParameterSymbol => null,
            ITypeSymbol type => type,
            IMethodSymbol or IPropertySymbol or IFieldSymbol or IEventSymbol => symbol.ContainingType,
            _ => null,
        };

    /// <summary>
    /// In Spec projects, everything inside a <c>LaminaSuite</c> subclass: the suite is the composition root that wires
    /// drivers. In Dsl projects, the public signatures LAM003 checks, so each location is reported once.
    /// </summary>
    private sealed class Exemptions(Layer layer, Compilation compilation, CancellationToken cancellationToken)
    {
        private readonly INamedTypeSymbol? _suite =
            layer == Layer.Spec ? compilation.GetTypeByMetadataName("Lamina.LaminaSuite") : null;

        private readonly DslSurface? _dslSurface =
            layer == Layer.Dsl ? DslSurface.For(compilation, cancellationToken) : null;

        internal bool Apply(SyntaxNode node, SemanticModel model, CancellationToken cancellationToken) =>
            IsInsideSuite(node, model, cancellationToken)
            || _dslSurface?.IsInCheckedSignature(node, model, cancellationToken) == true;

        private bool IsInsideSuite(SyntaxNode node, SemanticModel model, CancellationToken cancellationToken) =>
            _suite is not null
            && node.Ancestors().OfType<TypeDeclarationSyntax>().Any(declaration =>
                model.GetDeclaredSymbol(declaration, cancellationToken) is { } type && Types.DerivesFrom(type, _suite));
    }
}
