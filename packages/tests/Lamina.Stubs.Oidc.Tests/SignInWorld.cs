using System.Security.Claims;
using Lamina.Drivers.Http;
using Lamina.Stubs.Oidc.Issuer;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Lamina.Stubs.Oidc.Tests;

// The issuer, hosted in-process, and a relying party that signs in through ASP.NET Core's own OpenIdConnect and cookie
// handlers, as a cookie BFF does. Both listen on loopback, so the code flow crosses origins like the real thing. The run
// sees them as the SUT endpoints "identity" and "app".
public sealed class SignInWorld : IAsyncDisposable
{
    internal const string Secret = "oidc-tests-admin-secret";
    internal const string ClientId = "app";
    internal const string ClientSecret = "app-client-secret";

    private readonly WebApplication _issuer;
    private readonly WebApplication _app;
    private LaminaRun? _run;

    private SignInWorld(WebApplication issuer, WebApplication app, Uri identity, Uri appUri)
    {
        _issuer = issuer;
        _app = app;
        Identity = identity;
        App = appUri;
    }

    public Uri Identity { get; }

    public Uri App { get; }

    public LaminaRun Run => _run ?? throw new InvalidOperationException("The run hasn't started.");

    public Uri RedirectUri => new(App, "signin-oidc");

    // Each host binds port 0 and reads back the port it got, so no other process can take it in between. The relying party
    // starts first, because the issuer's client needs its redirect URIs; it only reads the issuer's address at its first
    // sign-in, after both have started.
    public static async Task<SignInWorld> CreateAsync()
    {
        Uri? identity = null;
        var relyingParty = RelyingParty(() => identity ?? throw new InvalidOperationException("The issuer hasn't started."));
        await relyingParty.StartAsync(TestContext.Current.CancellationToken);
        var app = BoundAddress(relyingParty);
        var issuer = IssuerApp.Build(Builder(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Lamina:Runtime:Secret"] = Secret,
            ["Issuer:Clients:0:ClientId"] = ClientId,
            ["Issuer:Clients:0:ClientSecret"] = ClientSecret,
            ["Issuer:Clients:0:RedirectUris:0"] = new Uri(app, "signin-oidc").ToString(),
            ["Issuer:Clients:0:PostLogoutRedirectUris:0"] = new Uri(app, "signout-callback-oidc").ToString(),
        }));
        await issuer.StartAsync(TestContext.Current.CancellationToken);
        identity = BoundAddress(issuer);
        var world = new SignInWorld(issuer, relyingParty, identity, app);
        world._run = await new OidcSuite(world).StartAsync(TestContext.Current.CancellationToken);
        return world;
    }

    public SpecScope Spec(string name) => Run.CreateScope(channel: null, specName: name);

    public async ValueTask DisposeAsync()
    {
        if (_run is not null)
        {
            await _run.DisposeAsync();
        }

        await _app.DisposeAsync();
        await _issuer.DisposeAsync();
    }

    internal static WebApplicationBuilder Builder(IReadOnlyDictionary<string, string?> settings)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(settings);
        return builder;
    }

    private static WebApplication RelyingParty(Func<Uri> identity)
    {
        var builder = Builder(new Dictionary<string, string?>(StringComparer.Ordinal));
        builder.Services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie()
            .AddOpenIdConnect(options =>
            {
                options.Authority = identity().ToString();
                options.RequireHttpsMetadata = false;
                options.ClientId = ClientId;
                options.ClientSecret = ClientSecret;
                options.ResponseType = "code";
                options.SaveTokens = true;
                options.MapInboundClaims = false;
                options.Scope.Add("email");
                options.TokenValidationParameters.NameClaimType = "name";
                options.TokenValidationParameters.RoleClaimType = "role";
                options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.NonceCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });
        builder.Services.AddAuthorization();
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/login", () => Results.Challenge(new AuthenticationProperties { RedirectUri = "/me" }, [OpenIdConnectDefaults.AuthenticationScheme]));
        app.MapGet("/me", (ClaimsPrincipal user) => Results.Json(user.Claims
                .GroupBy(claim => claim.Type, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(claim => claim.Value).ToArray(), StringComparer.Ordinal)))
            .RequireAuthorization();
        app.MapGet("/logout", () => Results.SignOut(
            new AuthenticationProperties { RedirectUri = "/signed-out" },
            [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]));
        app.MapGet("/signed-out", () => "signed out");
        return app;
    }

    private static Uri BoundAddress(WebApplication app) => new(app.Urls.Single());

    private sealed class OidcSuite(SignInWorld world) : LaminaSuite
    {
        protected override void Configure(LaminaBuilder builder)
        {
            builder.Configuration["Lamina:Runtime:Secret"] = Secret;
            builder
                .UseSut(sut => sut.AddProvider("oidc", _ => new OidcSut(world)))
                .AddChannel("api", isDefault: true)
                .AddStub<IdentityStub>()
                .AddHttpClient("app");
        }
    }

    private sealed class OidcSut(SignInWorld world) : ISystemUnderTest, ISutProvider
    {
        public IReadOnlyDictionary<string, string> Metadata { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        public Uri Endpoint(string name) => name switch
        {
            "identity" => world.Identity,
            "app" => world.App,
            _ => throw new KeyNotFoundException($"No endpoint '{name}'."),
        };

        public Task<ISystemUnderTest> StartAsync(CancellationToken ct) => Task.FromResult<ISystemUnderTest>(this);

        public Task WaitUntilReadyAsync(CancellationToken ct) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

public sealed class IdentityStub : OidcStub
{
    protected override string Resource => "identity";
}
