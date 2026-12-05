using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Runtime.AspNetCore.Tests;

public sealed class EchoTests
{
    [Fact]
    public async Task EchoAnswersTheServiceNameAndTheTestIdFromBaggage()
    {
        await using var app = await RuntimeApp.StartAsync();

        using var response = await EchoAsync(app, RuntimeApp.Secret, request => request.Headers.Add("baggage", "lamina.test=readiness-1"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"service":"orders","testId":"readiness-1"}""");
    }

    [Fact]
    public async Task EchoAnswersTheTestIdFromTheCookie()
    {
        await using var app = await RuntimeApp.StartAsync();

        using var response = await EchoAsync(app, RuntimeApp.Secret, request => request.Headers.Add("Cookie", "lamina-test=readiness-2"));

        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"service":"orders","testId":"readiness-2"}""");
    }

    [Fact]
    public async Task EchoAnswersANullTestIdWhenTheRequestHasNone()
    {
        await using var app = await RuntimeApp.StartAsync();

        using var response = await EchoAsync(app, RuntimeApp.Secret, _ => { });

        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"service":"orders","testId":null}""");
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("s3cret-and-more")]
    [InlineData("")]
    [InlineData(null)]
    public async Task EchoRefusesARequestWithoutTheSecret(string? secret)
    {
        await using var app = await RuntimeApp.StartAsync();

        using var response = await EchoAsync(app, secret, request => request.Headers.Add("baggage", "lamina.test=readiness-3"));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task EchoAllowsAnonymousRequestsWhenTheServiceRequiresAuthentication()
    {
        await using var app = await RuntimeApp.StartAsync(configure: builder =>
        {
            builder.Services.AddAuthentication("Never").AddScheme<AuthenticationSchemeOptions, NeverAuthenticates>("Never", _ => { });
            builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        });

        using var response = await EchoAsync(app, RuntimeApp.Secret, _ => { });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ADisabledRuntimeMapsNoEcho()
    {
        await using var app = await RuntimeApp.StartAsync(enabled: false);

        using var response = await EchoAsync(app, RuntimeApp.Secret, _ => { });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<HttpResponseMessage> EchoAsync(RuntimeApp app, string? secret, Action<HttpRequestMessage> configure)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/_lamina/echo", UriKind.Relative));
        if (secret is not null)
        {
            request.Headers.Add("Lamina-Secret", secret);
        }

        configure(request);
        return await app.Http.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private sealed class NeverAuthenticates(
        Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(AuthenticateResult.NoResult());
    }
}
