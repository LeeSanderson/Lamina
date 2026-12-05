using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace Folio.WebBff;

// A cookie BFF: a confidential OIDC client using code + PKCE, keeping the tokens in its encrypted session cookie.
internal static class BffAuthentication
{
    internal const string StaffPolicy = "staff";
    internal const string SubjectClaim = "sub";
    internal const string EmailClaim = "email";
    private const string NameClaim = "name";
    private const string RoleClaim = "role";
    private const string Section = "Authentication";
    private const string RequireHttpsMetadataSetting = $"{Section}:RequireHttpsMetadata";

    internal static void AddBffAuthentication(this WebApplicationBuilder builder)
    {
        var requireHttpsMetadata = builder.Configuration.GetValue(RequireHttpsMetadataSetting, defaultValue: true);
        if (!requireHttpsMetadata && builder.Environment.IsProduction())
        {
            throw new InvalidOperationException(
                $"The Web BFF refuses to start: {RequireHttpsMetadataSetting} is false and the environment is Production. " +
                "Only the acceptance profile, talking to a plain-HTTP test issuer, may turn it off.");
        }

        var settings = builder.Configuration.GetSection(Section);
        builder.Services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie(options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.LoginPath = "/login";
                options.Events.OnRedirectToLogin = context => AnswerApiWithAsync(context, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => AnswerApiWithAsync(context, StatusCodes.Status403Forbidden);
            })
            .AddOpenIdConnect(options =>
            {
                options.Authority = settings["Authority"];
                options.ClientId = settings["ClientId"];
                options.ClientSecret = settings["ClientSecret"];
                options.RequireHttpsMetadata = requireHttpsMetadata;
                options.ResponseType = "code";
                options.SaveTokens = true;
                options.MapInboundClaims = false;
                options.Scope.Add(EmailClaim);
                options.TokenValidationParameters.NameClaimType = NameClaim;
                options.TokenValidationParameters.RoleClaimType = RoleClaim;
                if (!requireHttpsMetadata)
                {
                    // Over plain HTTP the default Secure correlation and nonce cookies would never come back.
                    options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                    options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                    options.NonceCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                    options.NonceCookie.SameSite = SameSiteMode.Lax;
                }
            });

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(StaffPolicy, policy => policy.RequireRole(StaffPolicy));
    }

    internal static void MapBffAuthenticationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/login", ([Microsoft.AspNetCore.Mvc.FromQuery(Name = "returnUrl")] string? returnTo) => Results.Challenge(
            new AuthenticationProperties { RedirectUri = LocalOnly(returnTo) },
            [OpenIdConnectDefaults.AuthenticationScheme]));
        app.MapGet("/logout", () => Results.SignOut(
            new AuthenticationProperties { RedirectUri = "/" },
            [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]));
    }

    // An open redirect would let any site bounce a signed-in user anywhere.
    private static string LocalOnly(string? path) => path is not null && IsLocalPath(path) ? path : "/";

    private static bool IsLocalPath(string path) =>
        path.StartsWith('/') && !path.StartsWith("//", StringComparison.Ordinal) && !path.StartsWith("/\\", StringComparison.Ordinal);

    private static Task AnswerApiWithAsync(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        if (context.Request.Path.StartsWithSegments("/api", StringComparison.Ordinal))
        {
            context.Response.StatusCode = status;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }

        return Task.CompletedTask;
    }
}
