namespace Lamina.Stubs.WireMock.Tests;

// Keeps what failure evidence sources report, as the test framework adapter's sink would attach it.
internal sealed class RecordingSink : IEvidenceSink
{
    public Dictionary<string, (byte[] Bytes, string ContentType)> Files { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, string> Texts { get; } = new(StringComparer.Ordinal);

    public void AddFile(string name, byte[] bytes, string contentType) => Files.Add(name, (bytes, contentType));

    public void AddText(string name, string value) => Texts.Add(name, value);
}
