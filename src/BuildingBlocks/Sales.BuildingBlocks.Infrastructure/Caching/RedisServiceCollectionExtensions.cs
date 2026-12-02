using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sales.BuildingBlocks.Application.Caching;
using StackExchange.Redis;

namespace Sales.BuildingBlocks.Infrastructure.Caching;

public static class RedisServiceCollectionExtensions
{
    /// <summary>Registra Redis y <see cref="ICacheService"/>. Lee la cadena <c>ConnectionStrings:Redis</c>.</summary>
    public static IServiceCollection AddRedisCache(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:Redis'.");

        var options = ConfigurationOptions.Parse(connectionString);
        options.AbortOnConnectFail = false;

        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(options));
        services.AddSingleton<ICacheService, RedisCacheService>();
        return services;
    }
}
