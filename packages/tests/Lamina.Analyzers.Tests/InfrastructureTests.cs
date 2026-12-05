namespace Lamina.Analyzers.Tests;

public sealed class InfrastructureTests
{
    [Fact]
    public Task HttpClientInASpecIsAnError() =>
        new AnalyzerRun<InfrastructureAnalyzer>("Spec", """
            using System.Net.Http;
            using System.Threading.Tasks;

            class CheckoutSpecs
            {
                async Task Checks()
                {
                    using var client = new {|LAM001:HttpClient|}();
                    await client.{|LAM001:GetStringAsync|}("https://folio.test/books");
                }
            }
            """).RunAsync();

    [Fact]
    public Task DeclaringAnInfrastructureTypeIsCaughtEvenWhenUnused() =>
        new AnalyzerRun<InfrastructureAnalyzer>(
            "Dsl",
            """
            using System.Collections.Generic;
            using System.Net.Http;
            using Microsoft.Playwright;

            class Pages : List<{|LAM001:IPage|}>
            {
                private {|LAM001:IPage|}? page;

                void Takes({|LAM001:HttpResponseMessage|} response, IReadOnlyList<{|LAM001:IPage|}> pages)
                {
                    {|LAM001:HttpRequestMessage|}[] requests = [];
                }
            }
            """,
            Stubs.Playwright).RunAsync();

    [Fact]
    public Task EveryListedNamespaceAndItsChildrenAreCaught() =>
        new AnalyzerRun<InfrastructureAnalyzer>(
            "Dsl",
            """
            class Uses
            {
                System.Net.Http.Headers.{|LAM001:MediaTypeHeaderValue|}? header;
                System.Net.WebSockets.{|LAM001:ClientWebSocket|}? socket;
                WireMock.Server.{|LAM001:WireMockServer|}? server;
                Lamina.Drivers.Http.{|LAM001:HttpEndpoint|}? endpoint;
                Microsoft.Playwright.{|LAM001:IPage|}? page;
                Confluent.Kafka.{|LAM001:Producer|}? producer;
                OpenQA.Selenium.Appium.{|LAM001:AppiumDriver|}? app;
            }
            """,
            Stubs.Playwright,
            Stubs.WireMock,
            Stubs.LaminaDrivers,
            """
            namespace Confluent.Kafka { public class Producer { } }
            namespace OpenQA.Selenium.Appium { public class AppiumDriver { } }
            """).RunAsync();

    [Fact]
    public Task NamespacesMatchByWholeSegment() =>
        new AnalyzerRun<InfrastructureAnalyzer>(
            "Dsl",
            """
            using System.Net;

            class Uses
            {
                HttpStatusCode status;
                Lamina.Stubs.WireMock.WireMockStub? stub;
                System.Net.HttpX.Thing? thing;
            }
            """,
            Stubs.WireMock,
            "namespace System.Net.HttpX { public class Thing { } }").RunAsync();

    [Fact]
    public Task ADriverMayUseInfrastructure() =>
        new AnalyzerRun<InfrastructureAnalyzer>("Driver", """
            using System.Net.Http;

            class ApiDriver(HttpClient client)
            {
                HttpClient Client => client;
            }
            """).RunAsync();

    [Fact]
    public Task AProjectWithNoLayerMayUseInfrastructure() =>
        new AnalyzerRun<InfrastructureAnalyzer>(null, """
            using System.Net.Http;

            class Service(HttpClient client)
            {
                HttpClient Client => client;
            }
            """).RunAsync();

    [Fact]
    public Task TheImplicitHttpUsingIsNotAUse() =>
        new AnalyzerRun<InfrastructureAnalyzer>(
            "Spec",
            "global using global::System.Net.Http;",
            """
            using static System.Net.Http.HttpMethod;

            class CheckoutSpecs
            {
                string Name => "checkout";
            }
            """).RunAsync();

    [Fact]
    public Task EverythingInsideASuiteIsExemptInASpecProject() =>
        new AnalyzerRun<InfrastructureAnalyzer>(
            "Spec",
            """
            using System;
            using System.Net.Http;
            using Lamina;

            class FolioSuite : LaminaSuite
            {
                HttpClient client = new HttpClient();

                class Handler : DelegatingHandler { }

                Func<HttpMessageHandler> handler = () => new HttpClientHandler();
            }

            class CheckoutSpecs
            {
                {|LAM001:HttpClient|}? client;
            }
            """,
            Stubs.LaminaSuite).RunAsync();

    [Fact]
    public Task ASuiteInADslProjectIsNotExempt() =>
        new AnalyzerRun<InfrastructureAnalyzer>(
            "Dsl",
            """
            using System.Net.Http;
            using Lamina;

            class FolioSuite : LaminaSuite
            {
                {|LAM001:HttpClient|}? client;
            }
            """,
            Stubs.LaminaSuite).RunAsync();

    [Fact]
    public Task APublicDslSignatureIsLeftToLam003SoItIsReportedOnce() =>
        new AnalyzerRun<InfrastructureAnalyzer>(
            "Dsl",
            """
            using System.Net.Http;
            using Lamina.Dsl;

            public sealed class ShoppingDsl : LaminaDsl
            {
                public HttpResponseMessage PlaceOrder(HttpClient client) => new {|LAM001:HttpResponseMessage|}();

                public HttpClient? Client;

                private {|LAM001:HttpClient|}? hidden;
            }
            """,
            Stubs.LaminaDsl).RunAsync();

    [Fact]
    public Task GeneratedCodeIsSkipped() =>
        new AnalyzerRun<InfrastructureAnalyzer>("Spec", """
            // <auto-generated/>
            using System.Net.Http;

            class CheckoutSpecs_Api
            {
                HttpClient? client;
            }
            """).RunAsync();
}
