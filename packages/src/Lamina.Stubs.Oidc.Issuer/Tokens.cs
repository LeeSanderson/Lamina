using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Lamina.Stubs.Oidc.Issuer;

// Stamped on real time: a cookie BFF validates the id token once, at sign-in, and its session follows its own cookie.
internal sealed class Tokens(SigningKey key, TimeProvider time)
{
    private const int LifetimeSeconds = 3600;
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(LifetimeSeconds);

    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false };

    internal Dictionary<string, object> For(Grant grant, string issuer)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var claims = Claims(grant);
        var idTokenClaims = new Dictionary<string, object>(claims, StringComparer.Ordinal) { ["auth_time"] = EpochTime.GetIntDate(now) };
        if (grant.Nonce is not null)
        {
            idTokenClaims["nonce"] = grant.Nonce;
        }

        return new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["access_token"] = Create(claims, grant, issuer, now),
            ["id_token"] = Create(idTokenClaims, grant, issuer, now),
            ["token_type"] = "Bearer",
            ["expires_in"] = LifetimeSeconds,
            ["scope"] = grant.Scope,
        };
    }

    private static Dictionary<string, object> Claims(Grant grant)
    {
        var claims = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["sub"] = grant.User,
            ["name"] = grant.User,
            ["email"] = $"{grant.User}@folio.test",
        };
        if (grant.SignIn.Roles.Count > 0)
        {
            claims["role"] = grant.SignIn.Roles.ToArray();
        }

        foreach (var (type, value) in grant.SignIn.Claims)
        {
            claims[type] = value;
        }

        return claims;
    }

    private string Create(Dictionary<string, object> claims, Grant grant, string issuer, DateTime now) =>
        _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = grant.ClientId,
            IssuedAt = now,
            NotBefore = now,
            Expires = now + Lifetime,
            Claims = claims,
            SigningCredentials = key.Credentials,
        });
}
