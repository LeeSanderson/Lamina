using System;
using Microsoft.CodeAnalysis;

namespace Lamina.Analyzers;

/// <summary>
/// The fixed list of namespaces that only drivers may use. A namespace matches by whole segments, so
/// <c>System.Net.Http.Headers</c> matches <c>System.Net.Http</c> but <c>System.Net</c> and <c>Lamina.Stubs.WireMock</c>
/// match nothing.
/// </summary>
internal static class InfrastructureNamespaces
{
    private static readonly string[] Listed =
    [
        "Microsoft.Playwright",
        "System.Net.Http",
        "System.Net.WebSockets",
        "WireMock",
        "Confluent.Kafka",
        "OpenQA.Selenium",
        "Lamina.Drivers",
    ];

    /// <summary>
    /// Returns the listed namespace that <paramref name="type"/> belongs to, or null.
    /// </summary>
    internal static string? Of(ITypeSymbol type)
    {
        var ns = type.ContainingNamespace;
        if (ns is null || ns.IsGlobalNamespace)
        {
            return null;
        }

        var name = ns.ToDisplayString();
        return Array.Find(Listed, listed =>
            name.Equals(listed, StringComparison.Ordinal) || name.StartsWith(listed + ".", StringComparison.Ordinal));
    }
}
