using Microsoft.CodeAnalysis.Diagnostics;

namespace Lamina.Analyzers;

internal enum Layer
{
    None,
    Spec,
    Dsl,
    Driver,
    Unknown,
}

internal static class LaminaLayer
{
    private const string Property = "build_property.LaminaLayer";

    internal static Layer Of(AnalyzerOptions options) =>
        RawValue(options)?.ToUpperInvariant() switch
        {
            null or "" => Layer.None,
            "SPEC" => Layer.Spec,
            "DSL" => Layer.Dsl,
            "DRIVER" => Layer.Driver,
            _ => Layer.Unknown,
        };

    internal static string? RawValue(AnalyzerOptions options) =>
        options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(Property, out var value) ? value.Trim() : null;
}
