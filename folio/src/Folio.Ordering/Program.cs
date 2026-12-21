using Folio.Ordering;
using Folio.ServiceDefaults;
using Lamina.Runtime;
using Lamina.Runtime.AspNetCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddLaminaRuntime();
builder.AddNpgsqlDbContext<OrderingDbContext>("ordering-db");
builder.Services.AddSingleton(TimeProvider.System);
builder.AddServiceClients();
builder.AddKafkaProducer<string, byte[]>("kafka");
builder.Services.AddSingleton<OrderEventPublisher>();
builder.Services.AddScoped<OrderBook>();

var app = builder.Build();
app.UseLaminaRuntime();
app.EnableHealthCheckEndpointsInDevEnvironments();
app.MapLaminaEndpoints();
app.MapOrderEndpoints();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<OrderingDbContext>().Database.MigrateAsync();
}

await app.RunAsync();
