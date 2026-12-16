using System.Security.Cryptography;
using Aspire.Hosting.Dotnet;

namespace Folio.AppHost;

internal static class OidcIssuer
{
    private const string IssuerProject = "../../../packages/src/Lamina.Stubs.Oidc.Issuer";
    private const string WebBffClientId = "web-bff";
    private const int HostPort = 5186;
    private const int ClientSecretBytes = 32;

    internal static IResourceBuilder<DotnetProjectResource> AddOidcIssuer(this IDistributedApplicationBuilder builder, string name) =>
        builder.AddDotnetProject(name, IssuerProject)
            .WithEndpoint("http", endpoint => endpoint.Port = HostPort)
            .WithEnvironment("Lamina__Runtime__Secret", builder.Configuration["Acceptance:LaminaRuntimeSecret"])
            .WithHttpHealthCheck("/.well-known/openid-configuration");

    internal static IResourceBuilder<DotnetProjectResource> WithSignInThrough(
        this IResourceBuilder<DotnetProjectResource> webBff,
        IResourceBuilder<DotnetProjectResource> issuer)
    {
        var clientSecret = Convert.ToHexString(RandomNumberGenerator.GetBytes(ClientSecretBytes));
        var webBffEndpoint = webBff.GetEndpoint("http");
        issuer
            .WithEnvironment("Issuer__Clients__0__ClientId", WebBffClientId)
            .WithEnvironment("Issuer__Clients__0__ClientSecret", clientSecret)
            .WithEnvironment("Issuer__Clients__0__RedirectUris__0", ReferenceExpression.Create($"{webBffEndpoint}/signin-oidc"))
            .WithEnvironment("Issuer__Clients__0__PostLogoutRedirectUris__0", ReferenceExpression.Create($"{webBffEndpoint}/signout-callback-oidc"));

        return webBff
            .WithEnvironment("Authentication__Authority", issuer.GetEndpoint("http"))
            .WithEnvironment("Authentication__ClientId", WebBffClientId)
            .WithEnvironment("Authentication__ClientSecret", clientSecret)
            .WithEnvironment("Authentication__RequireHttpsMetadata", "false")
            .WaitFor(issuer);
    }
}
