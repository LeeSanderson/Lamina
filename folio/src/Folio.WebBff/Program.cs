using Folio.ServiceDefaults;
using Folio.WebBff;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddBffAuthentication();
builder.AddFolioServiceClients();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultEndpoints();
app.MapBffAuthenticationEndpoints();
app.MapMeEndpoints();
app.MapBookEndpoints();
app.MapOrderEndpoints();
await app.RunAsync();
