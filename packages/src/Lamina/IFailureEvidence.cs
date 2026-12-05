namespace Lamina;

/// <summary>
/// Something that can explain a failing spec, such as a browser session or a stub's journal. Asked only when the spec has
/// failed, before its scope is disposed. Enlist it with <see cref="SpecScope.Enlist"/> once it has something to report, or
/// register it as a scoped <see cref="IFailureEvidence"/> service to be asked in every failing spec.
/// </summary>
public interface IFailureEvidence
{
    Task CollectAsync(IEvidenceSink sink);
}
