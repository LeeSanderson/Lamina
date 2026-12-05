namespace Lamina.Runtime;

// Registered only when the runtime is enabled, so its presence is the switch for the ASP.NET Core parts.
internal sealed record LaminaRuntimeSettings(string Secret);
