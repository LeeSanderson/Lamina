using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lamina.Analyzers;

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

        return new DslSurface(dslBase, NonDslConstructorDependenciesOfDsls(compilation, dslBase, cancellationToken));
    }

    private static ImmutableHashSet<ITypeSymbol> NonDslConstructorDependenciesOfDsls(
        Compilation compilation, INamedTypeSymbol dslBase, CancellationToken cancellationToken) =>
        TypesIn(compilation.Assembly.GlobalNamespace, cancellationToken)
            .Where(type => Types.DerivesFrom(type, dslBase))
            .SelectMany(dsl => dsl.Constructors)
            .SelectMany(constructor => constructor.Parameters)
            .Select(parameter => parameter.Type)
            .Where(type => type is not INamedTypeSymbol named || !Types.DerivesFrom(named, dslBase))
            .ToImmutableHashSet<ITypeSymbol>(SymbolEqualityComparer.Default);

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

    internal ITypeSymbol? FirstCapabilityOrInfrastructureTypeIn(ISymbol member) =>
        SignatureTypes(member)
            .Select(type => Types.FindInTypeOrItsArguments(type, part => _capabilities.Contains(part) || InfrastructureNamespaces.Of(part) is not null))
            .FirstOrDefault(found => found is not null);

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
