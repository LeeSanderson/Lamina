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

    /// <summary>
    /// Returns the first part of <paramref name="type"/> that matches, looking into generic arguments, arrays and
    /// pointers, or null.
    /// </summary>
    internal static ITypeSymbol? Find(ITypeSymbol type, Func<ITypeSymbol, bool> match) =>
        type switch
        {
            IArrayTypeSymbol array => Find(array.ElementType, match),
            IPointerTypeSymbol pointer => Find(pointer.PointedAtType, match),
            _ when match(type) => type,
            INamedTypeSymbol named => named.TypeArguments.Select(argument => Find(argument, match)).FirstOrDefault(found => found is not null),
            _ => null,
        };
}
