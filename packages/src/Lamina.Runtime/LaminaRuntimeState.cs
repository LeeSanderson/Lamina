using Microsoft.Extensions.Logging;

namespace Lamina.Runtime;

// The context API is static, as Baggage.Current is, so whether the runtime is enabled is process-wide: set while an enabled host runs.
internal static class LaminaRuntimeState
{
    internal const string LoggerCategory = "Lamina.Runtime";

    private static ILoggerFactory? _loggers;

    internal static bool IsEnabled => Volatile.Read(ref _loggers) is not null;

    internal static ILogger? CreateLogger() => Volatile.Read(ref _loggers)?.CreateLogger(LoggerCategory);

    internal static void Enable(ILoggerFactory loggers) => Volatile.Write(ref _loggers, loggers);

    internal static void Disable(ILoggerFactory loggers) => Interlocked.CompareExchange(ref _loggers, null, loggers);
}
