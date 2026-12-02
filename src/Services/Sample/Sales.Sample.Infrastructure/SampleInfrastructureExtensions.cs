using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sales.BuildingBlocks.Infrastructure.Caching;
using Sales.BuildingBlocks.Infrastructure.Messaging;
using Sales.BuildingBlocks.Infrastructure.Mongo;
using Sales.Sample.Application.Abstractions;
using Sales.Sample.Infrastructure.Messaging;
using Sales.Sample.Infrastructure.Mongo;
using Sales.Sample.Infrastructure.Persistence;

namespace Sales.Sample.Infrastructure;

public static class SampleInfrastructureExtensions
{
    public const string ServiceName = "sample";

    /// <summary>
    /// Registra SQL Server (escritura y lectura), MongoDB, Redis y la mensajería del servicio.
    /// Cadenas requeridas: <c>WriteConnection</c>, <c>Mongo</c> y <c>Redis</c> (opcional: <c>ReadConnection</c>).
    /// </summary>
    public static IServiceCollection AddSampleInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var writeConnection = configuration.GetConnectionString("WriteConnection")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:WriteConnection'.");
        var readConnection = configuration.GetConnectionString("ReadConnection");
        if (string.IsNullOrWhiteSpace(readConnection))
        {
            readConnection = writeConnection;
        }

        services.AddDbContext<SampleDbContext>(o => o.UseSqlServer(writeConnection));
        services.AddDbContext<SampleReadDbContext>(o => o
            .UseSqlServer(readConnection)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

        services.AddScoped<ISampleItemWriteRepository, SampleItemWriteRepository>();
        services.AddScoped<ISampleItemReadRepository, SampleItemReadRepository>();

        services.AddMongo(configuration);
        services.AddRedisCache(configuration);
        services.AddMessaging<SampleDbContext>(
            configuration,
            ServiceName,
            typeof(SampleItemCreatedConsumer).Assembly);

        return services;
    }
}
