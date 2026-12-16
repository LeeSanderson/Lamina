namespace Folio.AppHost;

internal static class LaminaRuntime
{
    internal static IResourceBuilder<T> WithLaminaRuntime<T>(this IResourceBuilder<T> project)
        where T : IResourceWithEnvironment =>
        project
            .WithEnvironment("Lamina__Runtime__Enabled", "true")
            .WithEnvironment("Lamina__Runtime__Secret", project.ApplicationBuilder.Configuration["Acceptance:LaminaRuntimeSecret"]);
}
