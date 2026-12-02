using System.Net.Sockets;
using Sales.BuildingBlocks.Web.Health;
using Sales.BuildingBlocks.Web.Observability;
using Sales.Gateway;

var builder = WebApplication.CreateBuilder(args);

builder.AddSalesObservability("gateway");

// Sin cadenas de conexión, solo registra el check "self": el Gateway no tiene dependencias propias.
builder.Services.AddSalesHealthChecks(builder.Configuration);

var proxy = builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// Con varias réplicas en Docker, el nombre del servicio (por ejemplo "sample") resuelve a varias IP.
// El resolver DNS crea un destino por IP, y así RoundRobin y los health checks actúan por instancia.
if (builder.Configuration.GetValue<bool>("Gateway:UseDnsDestinationResolver"))
{
    proxy.AddDnsDestinationResolver(o =>
    {
        o.AddressFamily = AddressFamily.InterNetwork;
        o.RefreshPeriod = TimeSpan.FromSeconds(
            builder.Configuration.GetValue("Gateway:DnsRefreshSeconds", 30));
    });
}

var app = builder.Build();

app.UseMiddleware<GatewayCorrelationMiddleware>();
app.MapSalesHealthChecks();
app.MapReverseProxy();

app.Run();
