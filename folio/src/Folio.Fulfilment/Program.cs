using Folio.Fulfilment;
using Folio.ServiceDefaults;
using Lamina.Runtime;
using Lamina.Runtime.AspNetCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddLaminaRuntime();
builder.AddNpgsqlDbContext<FulfilmentDbContext>("fulfilment-db");
builder.Services.AddSingleton(TimeProvider.System);
builder.AddShipmentBooking();
builder.AddOrderCompletedConsumer();

var app = builder.Build();
app.UseLaminaRuntime();
app.MapDefaultEndpoints();
app.MapLaminaEndpoints();
app.MapShipmentEndpoints();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<FulfilmentDbContext>().Database.MigrateAsync();
}

await app.RunAsync();
