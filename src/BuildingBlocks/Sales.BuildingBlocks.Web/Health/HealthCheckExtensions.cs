using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Driver;

namespace Sales.BuildingBlocks.Web.Health;

public static class HealthCheckExtensions
{
    public const string LiveTag = "live";
    public const string ReadyTag = "ready";

    /// <summary>
    /// Registra los health checks del servicio. Las dependencias se agregan solo si existe su cadena de conexión:
    /// <c>WriteConnection</c> (SQL Server), <c>Mongo</c> y <c>Redis</c>. El check del bus de MassTransit
    /// (RabbitMQ) lo registra MassTransit con la etiqueta <c>ready</c>.
    /// </summary>
    public static IServiceCollection AddSalesHealthChecks(this IServiceCollection services, IConfiguration configuration)
    {
        var checks = services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: [LiveTag]);

        var sql = configuration.GetConnectionString("WriteConnection");
        if (!string.IsNullOrWhiteSpace(sql))
        {
            checks.AddSqlServer(sql, name: "sqlserver", tags: [ReadyTag]);
        }

        if (!string.IsNullOrWhiteSpace(configuration.GetConnectionString("Mongo")))
        {
            checks.AddMongoDb(
                sp => sp.GetRequiredService<IMongoClient>(),
                name: "mongodb",
                tags: [ReadyTag]);
        }

        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
        {
            checks.AddRedis(redis, name: "redis", tags: [ReadyTag]);
        }

        return services;
    }

    /// <summary>Expone <c>/health/live</c> (proceso vivo) y <c>/health/ready</c> (dependencias).</summary>
    public static IEndpointRouteBuilder MapSalesHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health/live", new() { Predicate = r => r.Tags.Contains(LiveTag) });
        endpoints.MapHealthChecks("/health/ready", new() { Predicate = r => r.Tags.Contains(ReadyTag) });
        return endpoints;
    }
}
