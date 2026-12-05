namespace Folio.AppHost;

internal static class LaminaRuntime
{
    // The acceptance profile enables the Lamina runtime in every Folio service. The secret is committed and not secret: the
    // runtime's fence, not the secret, keeps it out of production (Plan.md §6.8).
    internal static IResourceBuilder<T> WithLaminaRuntime<T>(this IResourceBuilder<T> project)
        where T : IResourceWithEnvironment =>
        project
            .WithEnvironment("Lamina__Runtime__Enabled", "true")
            .WithEnvironment("Lamina__Runtime__Secret", project.ApplicationBuilder.Configuration["Acceptance:LaminaRuntimeSecret"]);
}
