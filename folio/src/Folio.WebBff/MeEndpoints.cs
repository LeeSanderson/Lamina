using System.Security.Claims;

namespace Folio.WebBff;

internal static class MeEndpoints
{
    internal static void MapMeEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/me", (ClaimsPrincipal user) => Results.Ok(new Me(
                user.Identity?.Name ?? "",
                user.FindFirst(BffAuthentication.EmailClaim)?.Value,
                [.. user.FindAll(user.Identities.First().RoleClaimType).Select(role => role.Value)])))
            .RequireAuthorization();

    internal sealed record Me(string Name, string? Email, IReadOnlyList<string> Roles);
}
