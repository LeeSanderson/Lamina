using System.Text;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.XunitV3.Tests.Samples;

// Reports what's on the shelf, and whether the spec's services were still alive when it was asked.
public sealed class ShelfEvidence(SpecScope scope) : IFailureEvidence
{
    public Task CollectAsync(IEvidenceSink sink)
    {
        TestContext.Current.TestOutputHelper?.WriteLine("Collecting shelf evidence");
        sink.AddFile("shelf.txt", Encoding.UTF8.GetBytes($"Shelved: {scope.Aliases.For("Dune")}"), "text/plain");
        sink.AddText("services", ServicesState());
        return Task.CompletedTask;
    }

    private string ServicesState()
    {
        try
        {
            scope.Services.GetRequiredService<LibraryDsl>();
            return "alive";
        }
        catch (ObjectDisposedException)
        {
            return "disposed";
        }
    }
}
