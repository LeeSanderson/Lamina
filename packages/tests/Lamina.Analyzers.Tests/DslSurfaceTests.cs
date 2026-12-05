namespace Lamina.Analyzers.Tests;

public sealed class DslSurfaceTests
{
    private const string Catalogue = """
        public interface ICatalogueDriver { }

        public sealed class CatalogueBook { }
        """;

    [Fact]
    public Task APublicDslMemberExposingAnInfrastructureTypeIsAWarning() =>
        new AnalyzerRun<DslSurfaceAnalyzer>(
            "Dsl",
            """
            using System.Net.Http;
            using System.Threading.Tasks;
            using Lamina.Dsl;

            public sealed class ShoppingDsl : LaminaDsl
            {
                public Task<HttpResponseMessage> {|LAM003:PlaceOrder|}() => Task.FromResult(new HttpResponseMessage());
            }
            """,
            Stubs.LaminaDsl).RunAsync();

    [Fact]
    public Task APublicDslMemberExposingACapabilityIsAWarning() =>
        new AnalyzerRun<DslSurfaceAnalyzer>(
            "Dsl",
            """
            using System.Collections.Generic;
            using Lamina.Dsl;

            public sealed class CatalogueDsl(ICatalogueDriver driver) : LaminaDsl
            {
                public ICatalogueDriver {|LAM003:Driver|} => driver;

                public ICatalogueDriver[] {|LAM003:Drivers|} = [];

                public void {|LAM003:Use|}(IReadOnlyList<ICatalogueDriver> drivers) { }

                public CatalogueBook Book(string title) => new();
            }
            """,
            Stubs.LaminaDsl,
            Catalogue).RunAsync();

    [Fact]
    public Task MembersThatAreNotPublicApiAreNotChecked() =>
        new AnalyzerRun<DslSurfaceAnalyzer>(
            "Dsl",
            """
            using System;
            using System.Net.Http;
            using Lamina.Dsl;

            public interface IExposesDriver
            {
                ICatalogueDriver Driver { get; }
            }

            public abstract class BaseDsl : LaminaDsl
            {
                public abstract ICatalogueDriver {|LAM003:Current|} { get; }
            }

            public sealed class CatalogueDsl(ICatalogueDriver driver) : BaseDsl, IExposesDriver
            {
                public override ICatalogueDriver Current => driver;

                ICatalogueDriver IExposesDriver.Driver => driver;

                internal ICatalogueDriver Internal => driver;

                private HttpClient? client;

                public event Action<HttpResponseMessage>? {|LAM003:Received|};
            }

            internal sealed class HiddenDsl(ICatalogueDriver driver) : LaminaDsl
            {
                public ICatalogueDriver Driver => driver;
            }

            public sealed class NotADsl(ICatalogueDriver driver)
            {
                public ICatalogueDriver Driver => driver;
            }
            """,
            Stubs.LaminaDsl,
            Catalogue).RunAsync();

    [Fact]
    public Task ADslTakingAnotherDslDoesNotMakeItACapability() =>
        new AnalyzerRun<DslSurfaceAnalyzer>(
            "Dsl",
            """
            using Lamina.Dsl;

            public sealed class CatalogueDsl : LaminaDsl { }

            public sealed class ShoppingDsl(CatalogueDsl catalogue) : LaminaDsl
            {
                public CatalogueDsl Catalogue => catalogue;
            }
            """,
            Stubs.LaminaDsl).RunAsync();

    [Fact]
    public Task OnlyDslProjectsAreChecked() =>
        new AnalyzerRun<DslSurfaceAnalyzer>(
            "Driver",
            """
            using Lamina.Dsl;

            public sealed class CatalogueDsl(ICatalogueDriver driver) : LaminaDsl
            {
                public ICatalogueDriver Driver => driver;
            }
            """,
            Stubs.LaminaDsl,
            Catalogue).RunAsync();
}
