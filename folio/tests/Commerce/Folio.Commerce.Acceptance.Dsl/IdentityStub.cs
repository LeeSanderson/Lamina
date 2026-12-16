using Lamina.Stubs.Oidc;

namespace Folio.Commerce.Acceptance.Dsl;

public sealed class IdentityStub : OidcStub
{
    protected override string Resource => "identity";
}
