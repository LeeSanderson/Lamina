using Folio.AppHost;

const string healthPath = "/health";
const int catalogueHostPort = 5181;
const int paymentProviderPort = 5185;
const int carrierPort = 5188;
const int emailGatewayPort = 5190;

var builder = DistributedApplication.CreateBuilder(args);
FolioProfile.EnsureSupported(builder.Configuration);
var units = FolioUnits.From(builder.Configuration);

var kafka = units.NeedKafka ? builder.AddFolioKafka("kafka") : null;

// Every unit's services share this server, and each pools up to 100 connections. Postgres's default of 100 runs out when an
// acceptance suite runs 50 copies of each spec at once ("53300: sorry, too many clients already").
var postgres = builder.AddPostgres("postgres")
    .WithArgs("-c", "max_connections=500");

if (units.Has(FolioUnits.Commerce))
{
    var commerce = AddCommerce(builder, postgres, kafka!);
    if (units.Has(FolioUnits.Edge))
    {
        AddEdge(builder, commerce);
    }
}

if (units.Has(FolioUnits.Fulfilment))
{
    AddFulfilment(builder, postgres, kafka!);
}

if (units.Has(FolioUnits.Notifications))
{
    AddNotifications(builder, postgres, kafka!);
}

await builder.Build().RunAsync();

static CommerceServices AddCommerce(
    IDistributedApplicationBuilder builder,
    IResourceBuilder<PostgresServerResource> postgres,
    IResourceBuilder<KafkaServerResource> kafka)
{
    var catalogueDb = postgres.AddDatabase("catalogue-db");
    var customersDb = postgres.AddDatabase("customers-db");
    var orderingDb = postgres.AddDatabase("ordering-db");
    var paymentsDb = postgres.AddDatabase("payments-db");

    var catalogueCache = builder.AddFolioRedis("catalogue-cache");
    var paymentProvider = builder.AddWireMockStub("payment-provider", paymentProviderPort);

    // Pinned so the suites' committed Deployed settings can name it: the publisher's webhook goes straight to Catalogue.
    var catalogue = builder.AddDotnetProject("catalogue", "../Folio.Catalogue")
        .WithEndpoint("http", endpoint => endpoint.Port = catalogueHostPort)
        .WithReference(catalogueDb)
        .WaitFor(catalogueDb)
        .WithReference(catalogueCache)
        .WaitFor(catalogueCache)
        .WithLaminaRuntime()
        .WithHttpHealthCheck(healthPath);

    var customers = builder.AddDotnetProject("customers", "../Folio.Customers")
        .WithReference(customersDb)
        .WaitFor(customersDb)
        .WithLaminaRuntime()
        .WithHttpHealthCheck(healthPath);

    var payments = builder.AddDotnetProject("payments", "../Folio.Payments")
        .WithReference(paymentsDb)
        .WaitFor(paymentsDb)
        .WithReference(paymentProvider.GetEndpoint("http"))
        .WaitFor(paymentProvider)
        .WithEnvironment("PaymentProvider__Retry__FirstBackOff", builder.Configuration["Acceptance:PaymentRetryFirstBackOff"])
        .WithLaminaRuntime()
        .WithHttpHealthCheck(healthPath);

    var ordering = builder.AddDotnetProject("ordering", "../Folio.Ordering")
        .WithReference(orderingDb)
        .WaitFor(orderingDb)
        .WithReference(customers)
        .WaitFor(customers)
        .WithReference(catalogue)
        .WaitFor(catalogue)
        .WithReference(payments)
        .WaitFor(payments)
        .WithReference(kafka)
        .WaitFor(kafka)
        .WithLaminaRuntime()
        .WithHttpHealthCheck(healthPath);

    // Payments sends payment outcomes to Ordering, and Ordering waits for Payments, so this reference has no WaitFor.
    payments.WithReference(ordering);

    return new CommerceServices(catalogue, ordering);
}

static void AddEdge(IDistributedApplicationBuilder builder, CommerceServices commerce)
{
    var identity = builder.AddOidcIssuer("identity");

    builder.AddDotnetProject("web-bff", "../Folio.WebBff")
        .WithReference(commerce.Catalogue)
        .WaitFor(commerce.Catalogue)
        .WithReference(commerce.Ordering)
        .WaitFor(commerce.Ordering)
        .WithSignInThrough(identity)
        .WithLaminaRuntime()
        .WithHttpHealthCheck(healthPath);
}

static void AddFulfilment(
    IDistributedApplicationBuilder builder,
    IResourceBuilder<PostgresServerResource> postgres,
    IResourceBuilder<KafkaServerResource> kafka)
{
    var fulfilmentDb = postgres.AddDatabase("fulfilment-db");
    var carrier = builder.AddWireMockStub("carrier", carrierPort);

    builder.AddDotnetProject("fulfilment", "../Folio.Fulfilment")
        .WithReference(fulfilmentDb)
        .WaitFor(fulfilmentDb)
        .WithReference(carrier.GetEndpoint("http"))
        .WaitFor(carrier)
        .WithReference(kafka)
        .WaitFor(kafka)
        .WithEnvironment("Carrier__Booking__FirstBackOff", builder.Configuration["Acceptance:CarrierBookingFirstBackOff"])
        .WithEnvironment("Carrier__Booking__MaxBackOff", builder.Configuration["Acceptance:CarrierBookingMaxBackOff"])
        .WithLaminaRuntime()
        .WithHttpHealthCheck(healthPath);
}

static void AddNotifications(
    IDistributedApplicationBuilder builder,
    IResourceBuilder<PostgresServerResource> postgres,
    IResourceBuilder<KafkaServerResource> kafka)
{
    var notificationsDb = postgres.AddDatabase("notifications-db");
    var emailGateway = builder.AddWireMockStub("email-gateway", emailGatewayPort);

    builder.AddDotnetProject("notifications", "../Folio.Notifications")
        .WithReference(notificationsDb)
        .WaitFor(notificationsDb)
        .WithReference(emailGateway.GetEndpoint("http"))
        .WaitFor(emailGateway)
        .WithReference(kafka)
        .WaitFor(kafka)
        .WithEnvironment("EmailGateway__Dispatch__PollInterval", builder.Configuration["Acceptance:EmailDispatchPollInterval"])
        .WithEnvironment("EmailGateway__Dispatch__FirstBackOff", builder.Configuration["Acceptance:EmailDispatchFirstBackOff"])
        .WithEnvironment("EmailGateway__Dispatch__MaxBackOff", builder.Configuration["Acceptance:EmailDispatchMaxBackOff"])
        .WithLaminaRuntime()
        .WithHttpHealthCheck(healthPath);
}

internal sealed record CommerceServices(
    IResourceBuilder<Aspire.Hosting.Dotnet.DotnetProjectResource> Catalogue,
    IResourceBuilder<Aspire.Hosting.Dotnet.DotnetProjectResource> Ordering);
