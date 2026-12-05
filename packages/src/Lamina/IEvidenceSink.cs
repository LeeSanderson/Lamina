namespace Lamina;

/// <summary>
/// Where failure evidence goes. The test framework adapter supplies it, so a source never sees test-framework types.
/// </summary>
public interface IEvidenceSink
{
    void AddFile(string name, byte[] bytes, string contentType);

    void AddText(string name, string value);
}
