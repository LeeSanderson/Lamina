using System.Security.Cryptography;
using System.Text;

namespace Lamina.Stubs.Oidc.Issuer;

// The admin API OidcStub drives. Every call needs the Lamina-Secret header; the protocol endpoints stay open.
internal static class AdminEndpoints
{
    internal const string SecretSetting = "Lamina:Runtime:Secret";
    private const string SecretHeader = "Lamina-Secret";

    internal static void MapAdminEndpoints(this IEndpointRouteBuilder app, string secret)
    {
        var expected = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        var admin = app.MapGroup("/_lamina/oidc").AddEndpointFilter(async (context, next) =>
        {
            var given = context.HttpContext.Request.Headers[SecretHeader].ToString();
            return CryptographicOperations.FixedTimeEquals(expected, SHA256.HashData(Encoding.UTF8.GetBytes(given)))
                ? await next(context).ConfigureAwait(false)
                : Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: $"The {SecretHeader} header is missing or doesn't match {SecretSetting}.");
        });

        admin.MapPut("/sign-ins/{testId}/{user}", (string testId, string user, SignInRequest request, SignIns signIns) =>
        {
            signIns.Arrange(testId, user, new ArrangedSignIn(
                request.Roles ?? [],
                request.Claims ?? new Dictionary<string, string>(StringComparer.Ordinal)));
            return Results.NoContent();
        });
        admin.MapDelete("/sign-ins/{testId}", (string testId, SignIns signIns) =>
        {
            signIns.Forget(testId);
            return Results.NoContent();
        });
        admin.MapGet("/journal/{testId}", (string testId, Journal journal) => Results.Json(journal.For(testId)));
    }

    internal sealed record SignInRequest(IReadOnlyList<string>? Roles, IReadOnlyDictionary<string, string>? Claims);
}
