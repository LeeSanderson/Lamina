using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Lamina.Stubs.Oidc.Issuer;

// Codes live in memory for a few minutes of real time and can be redeemed once. Nothing else is kept: there's no session.
internal sealed class AuthorizationCodes(TimeProvider time)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<string, IssuedCode> _codes = new(StringComparer.Ordinal);

    internal string Issue(Grant grant)
    {
        var code = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        _codes[code] = new IssuedCode(grant, time.GetUtcNow() + Lifetime);
        return code;
    }

    internal Grant? Redeem(string code) =>
        _codes.TryRemove(code, out var issued) && issued.ExpiresAt > time.GetUtcNow() ? issued.Grant : null;

    private sealed record IssuedCode(Grant Grant, DateTimeOffset ExpiresAt);
}

internal sealed record Grant(
    string TestId,
    string User,
    string ClientId,
    string ReturnTo,
    string CodeChallenge,
    string? Nonce,
    string Scope,
    ArrangedSignIn SignIn);
