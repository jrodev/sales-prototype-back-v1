using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace Sales.BuildingBlocks.Infrastructure.Mongo;

public static class MongoServiceCollectionExtensions
{
    /// <summary>
    /// Registra el cliente y la base de datos de MongoDB.
    /// Lee <c>ConnectionStrings:Mongo</c> y <c>Mongo:Database</c>.
    /// </summary>
    public static IServiceCollection AddMongo(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Mongo")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:Mongo'.");
        var databaseName = configuration["Mongo:Database"]
            ?? throw new InvalidOperationException("Falta la configuración 'Mongo:Database'.");

        services.AddSingleton<IMongoClient>(_ => new MongoClient(connectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(databaseName));
        return services;
    }

    /// <summary>Crea un índice por <c>TenantId</c> en la colección indicada.</summary>
    public static async Task EnsureTenantIndexAsync<TDocument>(
        this IMongoCollection<TDocument> collection,
        string tenantIdFieldName = "TenantId",
        CancellationToken cancellationToken = default)
    {
        var keys = Builders<TDocument>.IndexKeys.Ascending(tenantIdFieldName);
        await collection.Indexes.CreateOneAsync(
            new CreateIndexModel<TDocument>(keys),
            cancellationToken: cancellationToken);
    }
}
