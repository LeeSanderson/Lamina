using Folio.ServiceDefaults;
using Folio.WebBff;
using Lamina.Runtime;
using Lamina.Runtime.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddLaminaRuntime();
builder.AddBffAuthentication();
builder.AddFolioServiceClients();

var app = builder.Build();
app.UseLaminaRuntime();
app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultEndpoints();
app.MapLaminaEndpoints();
app.MapBffAuthenticationEndpoints();
app.MapMeEndpoints();
app.MapBookEndpoints();
app.MapOrderEndpoints();
await app.RunAsync();
