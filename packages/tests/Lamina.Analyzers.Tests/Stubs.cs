namespace Lamina.Analyzers.Tests;

/// <summary>
/// Stand-ins for third-party and Lamina types, declared in their real namespaces. The rules match symbols by namespace
/// and name, so a stand-in is indistinguishable from the real type.
/// </summary>
internal static class Stubs
{
    public const string Playwright = """
        namespace Microsoft.Playwright
        {
            public interface IPage
            {
                System.Threading.Tasks.Task WaitForTimeoutAsync(float timeout);
            }
        }
        """;

    public const string WireMock = """
        namespace WireMock.Server
        {
            public class WireMockServer { }
        }

        namespace Lamina.Stubs.WireMock
        {
            public abstract class WireMockStub { }
        }
        """;

    public const string LaminaDrivers = """
        namespace Lamina.Drivers.Http
        {
            public class HttpEndpoint { }
        }
        """;

    public const string LaminaSuite = """
        namespace Lamina
        {
            public abstract class LaminaSuite { }
        }
        """;

    public const string LaminaDsl = """
        namespace Lamina.Dsl
        {
            public abstract class LaminaDsl { }
        }
        """;
}
