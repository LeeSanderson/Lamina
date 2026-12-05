namespace Lamina.XunitV3.Tests.Samples;

public sealed class ThrowingEvidence : IFailureEvidence
{
    public Task CollectAsync(IEvidenceSink sink) => throw new InvalidOperationException("The camera jammed.");
}
