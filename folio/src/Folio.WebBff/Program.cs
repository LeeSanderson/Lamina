using Folio.ServiceDefaults;
using Folio.WebBff;
using Lamina.Runtime;
using Lamina.Runtime.AspNetCore;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, WebRootPath = WebAppHosting.WebRoot });
builder.AddServiceDefaults();
builder.AddLaminaRuntime();
builder.AddBffAuthentication();
builder.AddFolioServiceClients();

var app = builder.Build();
app.UseLaminaRuntime();
app.UseAuthentication();
app.UseAuthorization();
app.EnableHealthCheckEndpointsInDevEnvironments();
app.MapLaminaEndpoints();
app.MapBffAuthenticationEndpoints();
app.MapMeEndpoints();
app.MapBookEndpoints();
app.MapOrderEndpoints();
app.MapWebApp();
await app.RunAsync();
