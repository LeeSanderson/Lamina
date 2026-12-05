using Folio.Fulfilment.Acceptance.Drivers;
using Folio.Fulfilment.Acceptance.Dsl;
using Folio.Fulfilment.Acceptance.Specs;
using Lamina;
using Lamina.Drivers.Kafka;
using Lamina.Dsl;
using Lamina.Stubs;
using Lamina.Sut.Aspire;
using Lamina.Sut.Deployed;
using Lamina.XunitV3;

[assembly: AssemblyFixture(typeof(LaminaFixture<FulfilmentSuite>))]
[assembly: TestFramework(typeof(LaminaTestFramework<FulfilmentSuite>))]

namespace Folio.Fulfilment.Acceptance.Specs;

public sealed class FulfilmentSuite : LaminaSuite
{
    protected override void Configure(LaminaBuilder builder) =>
        builder
            .UseSut(sut => sut.Aspire<Projects.Folio_AppHost>("--Profile", "acceptance", "--Units", "fulfilment,notifications").OrDeployed())
            .ExpectRuntime("fulfilment", "notifications")
            .AddChannel(FolioChannels.Api, isDefault: true)
            .AddApiDrivers(FolioChannels.Api)
            .AddKafka("kafka")
            .AddOrderEventsFeed()
            .AddStub<CarrierStub>()
            .AddStub<EmailGatewayStub>()
            .AddDslsFromAssemblyOf<CommerceDsl>();
}
