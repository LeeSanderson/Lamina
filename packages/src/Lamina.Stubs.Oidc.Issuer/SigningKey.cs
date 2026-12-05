using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Lamina.Stubs.Oidc.Issuer;

// Generated in memory at start-up and never stored: relying parties trust it through discovery and the JWKS.
internal sealed class SigningKey : IDisposable
{
    private const int KeySize = 2048;
    private const int KeyIdBytes = 8;

    private readonly RSA _rsa = RSA.Create(KeySize);

    internal SigningKey()
    {
        Key = new RsaSecurityKey(_rsa) { KeyId = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(KeyIdBytes)) };
        Credentials = new SigningCredentials(Key, SecurityAlgorithms.RsaSha256);
    }

    internal RsaSecurityKey Key { get; }

    internal SigningCredentials Credentials { get; }

    internal object Jwks()
    {
        var parameters = _rsa.ExportParameters(includePrivateParameters: false);
        return new
        {
            keys = new[]
            {
                new
                {
                    kty = "RSA",
                    use = "sig",
                    alg = SecurityAlgorithms.RsaSha256,
                    kid = Key.KeyId,
                    n = Base64UrlEncoder.Encode(parameters.Modulus),
                    e = Base64UrlEncoder.Encode(parameters.Exponent),
                },
            },
        };
    }

    public void Dispose() => _rsa.Dispose();
}
