using System.Collections.Concurrent;

namespace Lamina.Stubs.Oidc.Issuer;

// Pre-arranged sign-ins, keyed by (test ID, user). /authorize approves a request only when its baggage names a pair here.
internal sealed class SignIns
{
    private readonly ConcurrentDictionary<(string TestId, string User), ArrangedSignIn> _arranged = new();

    internal void Arrange(string testId, string user, ArrangedSignIn signIn) => _arranged[(testId, user)] = signIn;

    internal ArrangedSignIn? Find(string testId, string user) => _arranged.GetValueOrDefault((testId, user));

    internal void Forget(string testId)
    {
        foreach (var key in _arranged.Keys.Where(key => string.Equals(key.TestId, testId, StringComparison.Ordinal)))
        {
            _arranged.TryRemove(key, out _);
        }
    }
}

internal sealed record ArrangedSignIn(IReadOnlyList<string> Roles, IReadOnlyDictionary<string, string> Claims);
