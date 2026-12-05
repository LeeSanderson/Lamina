namespace Lamina.Stubs.Oidc.Issuer;

internal static class IssuerApp
{
    internal static WebApplication Build(string[] args) => Build(WebApplication.CreateSlimBuilder(args));

    internal static WebApplication Build(WebApplicationBuilder builder)
    {
        var secret = builder.Configuration[AdminEndpoints.SecretSetting];
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                $"The OIDC issuer can't start: {AdminEndpoints.SecretSetting} isn't set. The admin API needs it, as the Lamina-Secret header's value.");
        }

        builder.Services.AddSingleton(new IssuerClients(IssuerClient.Read(builder.Configuration)));
        builder.Services.AddSingleton(_ => new SigningKey());
        builder.Services.AddSingleton<Tokens>();
        builder.Services.AddSingleton<SignIns>();
        builder.Services.AddSingleton<AuthorizationCodes>();
        builder.Services.AddSingleton<Journal>();
        builder.Services.AddSingleton(TimeProvider.System);

        var app = builder.Build();
        app.MapProtocolEndpoints();
        app.MapAdminEndpoints(secret);
        return app;
    }
}
