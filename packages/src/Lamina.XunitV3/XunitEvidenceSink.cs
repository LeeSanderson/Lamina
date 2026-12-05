using Xunit;

namespace Lamina.XunitV3;

// Attaches evidence to the xUnit result. Files are also written to <folder>/<name>, because under xUnit's native runner TRX
// attachments otherwise land in the system temp folder (Plan.md §6.2).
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
