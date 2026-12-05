using Microsoft.CodeAnalysis;

namespace Lamina.Analyzers;

internal static class Rules
{
    private const string Category = "Lamina.Layers";

    internal static readonly DiagnosticDescriptor Infrastructure = new(
        "LAM001",
        "Spec and DSL code doesn't use infrastructure",
        "'{0}' is in '{1}', which {2} code must not use; reach it through a capability that a driver implements",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Specs and DSLs speak the domain's language. Browsers, HTTP, brokers and stubs belong in drivers.");

    internal static readonly DiagnosticDescriptor Sleep = new(
        "LAM002",
        "Don't wait for a fixed time",
        "'{0}' waits for a fixed time; wait for a condition with Eventually instead",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Fixed waits make specs slow when the system is fast and flaky when it is slow.");

    internal static readonly DiagnosticDescriptor DslSurface = new(
        "LAM003",
        "A DSL's public members speak the domain's language",
        "'{0}' exposes '{1}', a capability or infrastructure type; return a domain type instead",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A spec sees only its DSLs. A DSL member that hands out a driver or an infrastructure type lets the spec bypass the DSL.");
}
