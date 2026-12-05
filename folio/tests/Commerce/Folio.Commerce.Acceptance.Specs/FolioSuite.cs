using Folio.Commerce.Acceptance.Drivers;
using Folio.Commerce.Acceptance.Drivers.Web;
using Folio.Commerce.Acceptance.Dsl;
using Folio.Commerce.Acceptance.Specs;
using Lamina;
using Lamina.Drivers.Kafka;
using Lamina.Dsl;
using Lamina.Stubs;
using Lamina.Sut.Aspire;
using Lamina.Sut.Deployed;
using Lamina.XunitV3;

[assembly: AssemblyFixture(typeof(LaminaFixture<FolioSuite>))]
[assembly: TestFramework(typeof(LaminaTestFramework<FolioSuite>))]

namespace Folio.Commerce.Acceptance.Specs;

public sealed class FolioSuite : LaminaSuite
{
    protected override void Configure(LaminaBuilder builder) =>
        builder
            .UseSut(sut => sut.Aspire<Projects.Folio_AppHost>("--Profile", "acceptance", "--Units", "commerce,edge").OrDeployed())
            .ExpectRuntime("web-bff", "payments")
            .AddChannel(FolioChannels.Api, isDefault: true)
            .AddApiDrivers(FolioChannels.Api)
            .AddChannel(FolioChannels.Web)
            .AddWebDrivers(FolioChannels.Web)
            .AddKafka("kafka", kafka => kafka.Probe("folio.commerce.orders"))
            .AddOrderEventsProbe()
            .AddPublisherFeed()
            .AddStub<PaymentProviderStub>()
            .AddStub<IdentityStub>()
            .RequireEndpoint("payments") // The payment provider stub's webhooks go to Payments.
            .AddDslsFromAssemblyOf<CatalogueDsl>();
}
