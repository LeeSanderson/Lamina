using Xunit;

namespace Lamina.XunitV3;

internal sealed class XunitEvidenceSink(ITestContext context, string folder) : IEvidenceSink
{
    public void AddFile(string name, byte[] bytes, string contentType)
    {
        context.AddAttachment(name, bytes, contentType);
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, name), bytes);
    }

    public void AddText(string name, string value) => context.AddAttachment(name, value);
}
