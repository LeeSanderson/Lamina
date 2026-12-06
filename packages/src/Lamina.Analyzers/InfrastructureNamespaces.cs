using System;
using Microsoft.CodeAnalysis;

namespace Lamina.Analyzers;

internal static class InfrastructureNamespaces
{
    // Matched by whole segments: System.Net.Http.Headers matches System.Net.Http, but System.Net and
    // Lamina.Stubs.WireMock match nothing.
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
        return Array.Find(DriverOnly, listed =>
            name.Equals(listed, StringComparison.Ordinal) || name.StartsWith(listed + ".", StringComparison.Ordinal));
    }
}
