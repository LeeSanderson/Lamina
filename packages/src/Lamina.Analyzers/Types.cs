using System;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Lamina.Analyzers;

internal static class Types
{
    internal static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseType))
            {
                return true;
            }
        }

        return false;
    }

    internal static ITypeSymbol? FindInTypeOrItsArguments(ITypeSymbol type, Func<ITypeSymbol, bool> match) =>
        type switch
        {
            IArrayTypeSymbol array => FindInTypeOrItsArguments(array.ElementType, match),
            IPointerTypeSymbol pointer => FindInTypeOrItsArguments(pointer.PointedAtType, match),
            _ when match(type) => type,
            INamedTypeSymbol named => named.TypeArguments.Select(argument => FindInTypeOrItsArguments(argument, match)).FirstOrDefault(found => found is not null),
            _ => null,
        };
}
