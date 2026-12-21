using Folio.Notifications;
using Folio.ServiceDefaults;
using Lamina.Runtime;
using Lamina.Runtime.AspNetCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddLaminaRuntime();
builder.AddNpgsqlDbContext<NotificationsDbContext>("notifications-db");
builder.Services.AddSingleton(TimeProvider.System);
builder.AddEmailDispatch();
builder.AddShipmentCollectedConsumer();

var app = builder.Build();
app.UseLaminaRuntime();
app.EnableHealthCheckEndpointsInDevEnvironments();
app.MapLaminaEndpoints();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Database.MigrateAsync();
}

await app.RunAsync();
