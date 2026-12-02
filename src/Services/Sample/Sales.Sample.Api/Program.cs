using Sales.BuildingBlocks.Application;
using Sales.BuildingBlocks.Web;
using Sales.BuildingBlocks.Web.Health;
using Sales.BuildingBlocks.Web.Observability;
using Sales.Sample.Api.Endpoints;
using Sales.Sample.Application;
using Sales.Sample.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddSalesObservability(SampleInfrastructureExtensions.ServiceName);
builder.Services.AddWebBuildingBlocks();
builder.Services.AddApplicationBuildingBlocks(typeof(SampleApplicationMarker).Assembly);
builder.Services.AddSampleInfrastructure(builder.Configuration);
builder.Services.AddSalesHealthChecks(builder.Configuration);

var app = builder.Build();

// Migraciones e índices al arrancar. Las migraciones solo se aplican si ApplyMigrationsOnStartup es verdadero.
await SampleInfrastructureInitializer.InitializeAsync(
    app.Services,
    applyMigrations: app.Configuration.GetValue<bool>("ApplyMigrationsOnStartup"));

app.UseWebBuildingBlocks();
app.MapSalesHealthChecks();
app.MapSampleEndpoints();

app.Run();

// Permite usar WebApplicationFactory<Program> en las pruebas de integración (grupo 7).
public partial class Program;
