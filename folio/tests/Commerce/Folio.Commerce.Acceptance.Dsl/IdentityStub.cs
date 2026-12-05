using Lamina.Stubs.Oidc;

namespace Folio.Commerce.Acceptance.Dsl;

// Folio's identity provider in the acceptance profile: Lamina's OIDC issuer, which the AppHost runs as "identity".
public sealed class IdentityStub : OidcStub
{
    protected override string Resource => "identity";
}
