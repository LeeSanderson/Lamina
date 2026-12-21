using Folio.Customers;
using Folio.ServiceDefaults;
using Lamina.Runtime;
using Lamina.Runtime.AspNetCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddLaminaRuntime();
builder.AddNpgsqlDbContext<CustomersDbContext>("customers-db");

var app = builder.Build();
app.UseLaminaRuntime();
app.EnableHealthCheckEndpointsInDevEnvironments();
app.MapLaminaEndpoints();
app.MapCustomerEndpoints();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<CustomersDbContext>().Database.MigrateAsync();
}

await app.RunAsync();
