using Folio.Catalogue;
using Folio.ServiceDefaults;
using Lamina.Runtime;
using Lamina.Runtime.AspNetCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddLaminaRuntime();
builder.AddNpgsqlDbContext<CatalogueDbContext>("catalogue-db");
builder.AddRedisClient("catalogue-cache");
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<BookCache>();
builder.Services.AddScoped<BookPrices>();

var app = builder.Build();
app.UseLaminaRuntime();
app.EnableHealthCheckEndpointsInDevEnvironments();
app.MapLaminaEndpoints();
app.MapBookEndpoints();
app.MapReservationEndpoints();
app.MapPublisherWebhook();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<CatalogueDbContext>().Database.MigrateAsync();
}

await app.RunAsync();
