using System.Diagnostics.CodeAnalysis;

namespace Lamina.XunitV3.Tests.Samples;

[SuppressMessage("Blocker Code Smell", "S2699:Tests should include assertions", Justification = "These samples fail on purpose, for EvidenceTests.")]
public sealed class EvidenceSpecs : SampleSpec
{
    [Fact]
    public void AFailingSpecCarriesItsEvidence()
    {
        Scope.Enlist(new ShelfEvidence(Scope));
        Library.Shelve("Dune");
        Assert.Fail("The shelf is empty.");
    }

    [Fact]
    public void AThrowingSourceAddsAFooterLine()
    {
        Scope.Enlist(new ThrowingEvidence());
        Scope.Enlist(new ShelfEvidence(Scope));
        Assert.Fail("The shelf is empty.");
    }

    [Fact]
    public void APassingSpecCollectsNothing() => Scope.Enlist(new ShelfEvidence(Scope));
}
