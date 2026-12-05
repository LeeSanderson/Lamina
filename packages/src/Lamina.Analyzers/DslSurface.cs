using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lamina.Analyzers;

/// <summary>
/// The public members of a compilation's <c>LaminaDsl</c> subclasses, which LAM003 checks, and the capabilities they
/// must not expose: every constructor-parameter type of a <c>LaminaDsl</c> subclass that isn't itself a DSL.
/// </summary>
internal sealed class DslSurface
{
    private readonly INamedTypeSymbol _dslBase;
    private readonly ImmutableHashSet<ITypeSymbol> _capabilities;

    private DslSurface(INamedTypeSymbol dslBase, ImmutableHashSet<ITypeSymbol> capabilities)
    {
        _dslBase = dslBase;
        _capabilities = capabilities;
    }

    internal static DslSurface? For(Compilation compilation, CancellationToken cancellationToken)
    {
        if (compilation.GetTypeByMetadataName("Lamina.Dsl.LaminaDsl") is not { } dslBase)
        {
            return null;
        }

        var capabilities = TypesIn(compilation.Assembly.GlobalNamespace, cancellationToken)
            .Where(type => Types.DerivesFrom(type, dslBase))
            .SelectMany(dsl => dsl.Constructors)
            .SelectMany(constructor => constructor.Parameters)
            .Select(parameter => parameter.Type)
            .Where(type => type is not INamedTypeSymbol named || !Types.DerivesFrom(named, dslBase))
            .ToImmutableHashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        return new DslSurface(dslBase, capabilities);
    }

    /// <summary>
    /// Whether <paramref name="member"/> is a member LAM003 checks: declared public on a public <c>LaminaDsl</c>
    /// subclass, and not an override, an explicit implementation, an accessor or a constructor.
    /// </summary>
    internal bool IsChecked(ISymbol member) =>
        IsDeclaredHere(member)
        && IsPublicApi(member)
        && member.ContainingType is { } type && Types.DerivesFrom(type, _dslBase);

    private static bool IsDeclaredHere(ISymbol member) =>
        !member.IsImplicitlyDeclared && !member.IsOverride && member switch
        {
            IMethodSymbol method => method.MethodKind == MethodKind.Ordinary && method.ExplicitInterfaceImplementations.IsEmpty,
            IPropertySymbol property => property.ExplicitInterfaceImplementations.IsEmpty,
            IEventSymbol @event => @event.ExplicitInterfaceImplementations.IsEmpty,
            IFieldSymbol => true,
            _ => false,
        };

    /// <summary>
    /// Returns the first capability or infrastructure type in <paramref name="member"/>'s signature, or null.
    /// </summary>
    internal ITypeSymbol? Exposed(ISymbol member) =>
        SignatureTypes(member)
            .Select(type => Types.Find(type, part => _capabilities.Contains(part) || InfrastructureNamespaces.Of(part) is not null))
            .FirstOrDefault(found => found is not null);

    /// <summary>
    /// Whether <paramref name="node"/> is in the signature (not the body) of a member that LAM003 checks.
    /// </summary>
    internal bool IsInCheckedSignature(SyntaxNode node, SemanticModel model, CancellationToken cancellationToken) =>
        SignatureOwner(node) is { } owner
        && model.GetDeclaredSymbol(owner, cancellationToken) is { } member
        && IsChecked(member);

    private static SyntaxNode? SignatureOwner(SyntaxNode node)
    {
        var member = node.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        return member switch
        {
            MethodDeclarationSyntax method when method.ReturnType.Contains(node) || method.ParameterList.Contains(node) => method,
            BasePropertyDeclarationSyntax property when property.Type.Contains(node) => property,
            BaseFieldDeclarationSyntax field when field.Declaration.Type.Contains(node) => field.Declaration.Variables.FirstOrDefault(),
            _ => null,
        };
    }

    private static IEnumerable<ITypeSymbol> SignatureTypes(ISymbol member) =>
        member switch
        {
            IMethodSymbol method => method.Parameters.Select(parameter => parameter.Type).Prepend(method.ReturnType),
            IPropertySymbol property => property.Parameters.Select(parameter => parameter.Type).Prepend(property.Type),
            IFieldSymbol field => [field.Type],
            IEventSymbol @event => [@event.Type],
            _ => [],
        };

    private static bool IsPublicApi(ISymbol member)
    {
        for (var current = member; current is not null and not INamespaceSymbol; current = current.ContainingSymbol)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }
        }

        return true;
    }

    private static IEnumerable<INamedTypeSymbol> TypesIn(INamespaceOrTypeSymbol container, CancellationToken cancellationToken)
    {
        foreach (var member in container.GetMembers())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (member is INamespaceOrTypeSymbol nested)
            {
                if (member is INamedTypeSymbol type)
                {
                    yield return type;
                }

                foreach (var inner in TypesIn(nested, cancellationToken))
                {
                    yield return inner;
                }
            }
        }
    }
}
