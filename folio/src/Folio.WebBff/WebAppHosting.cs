namespace Folio.WebBff;

// Serves Folio.Web, the Blazor WebAssembly app, from the BFF's own origin: its published files, which the build copies
// under web/ (Folio.WebBff.csproj). Every route the app owns falls back to its index.html; /api/*, /login and /logout stay
// the BFF's.
internal static class WebAppHosting
{
    private const string ApiRoutes = "api/{**rest}";
    private const string AppPage = "index.html";

    private static readonly string AppFolder = Path.Combine(AppContext.BaseDirectory, "web");

    internal static string WebRoot { get; } = Path.Combine(AppFolder, "wwwroot");

    internal static void MapWebApp(this WebApplication app)
    {
        app.MapStaticAssets(Path.Combine(AppFolder, "Folio.Web.staticwebassets.endpoints.json"));
        app.MapFallback(ApiRoutes, () => Results.NotFound());
        app.MapFallbackToFile(AppPage);
    }
}
