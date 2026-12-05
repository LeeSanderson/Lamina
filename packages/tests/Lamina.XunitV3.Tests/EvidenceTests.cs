using System.Text;
using System.Text.RegularExpressions;

namespace Lamina.XunitV3.Tests;

public sealed partial class EvidenceTests(EvidenceRun samples) : IClassFixture<EvidenceRun>
{
    [Fact]
    public void AFailingSpecsEvidenceIsAttachedToItsResult()
    {
        var result = samples.Single("EvidenceSpecs", "AFailingSpecCarriesItsEvidence");
        var testId = TestIdOf(result);

        result.Passed.ShouldBeFalse();
        var (bytes, mediaType) = result.Attachments["shelf.txt"].AsByteArray();
        Encoding.UTF8.GetString(bytes).ShouldBe($"Shelved: Dune-{testId}");
        mediaType.ShouldBe("text/plain");
        result.Attachments["services"].AsString().ShouldBe("alive");
    }

    [Fact]
    public void AFailingSpecsEvidenceFilesAreWrittenUnderTheEvidencePathInATestIdFolder()
    {
        var result = samples.Single("EvidenceSpecs", "AFailingSpecCarriesItsEvidence");

        var file = Path.Combine(samples.EvidencePath, TestIdOf(result), "shelf.txt");
        File.ReadAllText(file).ShouldBe($"Shelved: Dune-{TestIdOf(result)}");
    }

    [Fact]
    public void ASourceThatThrowsAddsAFooterLineAndTheOtherSourcesStillReport()
    {
        var result = samples.Single("EvidenceSpecs", "AThrowingSourceAddsAFooterLine");

        var message = result.FailureMessage.ShouldNotBeNull();
        message.ShouldContain("The shelf is empty.");
        message.ShouldContain("· evidence from ThrowingEvidence failed: The camera jammed.");
        result.Attachments.ShouldContainKey("shelf.txt");
    }

    [Fact]
    public void APassingSpecCollectsNothing()
    {
        var result = samples.Single("EvidenceSpecs", "APassingSpecCollectsNothing");

        result.Passed.ShouldBeTrue(result.FailureMessage);
        result.Attachments.ShouldBeEmpty();
        result.Output.ShouldNotContain("Collecting shelf evidence");
        Directory.Exists(Path.Combine(samples.EvidencePath, TestIdOf(result))).ShouldBeFalse();
    }

    [Fact]
    public void EvidenceIsCollectedBeforeTheFooterIsWrittenAndBeforeTheScopeIsDisposed()
    {
        var result = samples.Single("EvidenceSpecs", "AFailingSpecCarriesItsEvidence");

        result.Output.IndexOf("Collecting shelf evidence", StringComparison.Ordinal)
            .ShouldBeLessThan(result.Output.IndexOf($"Test {TestIdOf(result)} on", StringComparison.Ordinal));
        result.Attachments["services"].AsString().ShouldBe("alive");
    }

    private static string TestIdOf(SampleResult result)
    {
        var id = TestId.Match(result.Output).Groups["id"].Value;
        id.ShouldNotBeNullOrEmpty(result.Output);
        return id;
    }

    [GeneratedRegex(@"Test (?<id>[a-z0-9]{6}) on", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TestId { get; }
}
