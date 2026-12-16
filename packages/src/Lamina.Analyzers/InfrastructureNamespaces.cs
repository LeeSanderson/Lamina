using System;
using Microsoft.CodeAnalysis;

namespace Lamina.Analyzers;

internal static class InfrastructureNamespaces
{
    private static readonly string[] DriverOnly =
    [
        "Microsoft.Playwright",
        "System.Net.Http",
        "System.Net.WebSockets",
        "WireMock",
        "Confluent.Kafka",
        "OpenQA.Selenium",
        "Lamina.Drivers",
    ];

    internal static string? Of(ITypeSymbol type)
    {
        var ns = type.ContainingNamespace;
        if (ns is null || ns.IsGlobalNamespace)
        {
            return null;
        }

        var name = ns.ToDisplayString();
        return Array.Find(DriverOnly, listed => IsSameOrNestedByWholeSegments(name, listed));
    }

    private static bool IsSameOrNestedByWholeSegments(string name, string listed) =>
        name.Equals(listed, StringComparison.Ordinal) || name.StartsWith(listed + ".", StringComparison.Ordinal);
}
