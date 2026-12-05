using Microsoft.CodeAnalysis;

namespace Lamina.Analyzers;

internal static class Rules
{
    private const string Category = "Lamina.Layers";

    internal static readonly DiagnosticDescriptor UnknownLayer = new(
        "LAM000",
        "LaminaLayer is Spec, Dsl or Driver",
        "LaminaLayer is '{0}', which isn't Spec, Dsl or Driver, so no layer rules apply to this project",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A misspelt layer would silently switch the layer rules off.",
        customTags: WellKnownDiagnosticTags.CompilationEnd);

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

    internal static readonly DiagnosticDescriptor WallClock = new(
        "LAM004",
        "Read the time from TimeProvider",
        "'{0}' reads the wall clock; inject TimeProvider and call GetUtcNow() so specs can control time",
        "Lamina.Time",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Lamina.Runtime replaces TimeProvider so specs can move time. Direct wall-clock reads don't move with it.");
}
