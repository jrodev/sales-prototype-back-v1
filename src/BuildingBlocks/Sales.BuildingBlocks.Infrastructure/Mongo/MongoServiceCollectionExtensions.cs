using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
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
        RegisterSerializers();

        var connectionString = configuration.GetConnectionString("Mongo")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:Mongo'.");
        var databaseName = configuration["Mongo:Database"]
            ?? throw new InvalidOperationException("Falta la configuración 'Mongo:Database'.");

        services.AddSingleton<IMongoClient>(_ => new MongoClient(connectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(databaseName));
        return services;
    }

    private static readonly object SerializerLock = new();
    private static bool _serializersRegistered;

    /// <summary>
    /// El driver 3.x de MongoDB no guarda ni filtra por <see cref="Guid"/> si no se indica su representación
    /// (lanza "GuidSerializer cannot serialize a Guid when GuidRepresentation is Unspecified").
    /// Se usa el formato estándar (UUID, subtipo binario 4). El registro es global y solo puede hacerse una vez.
    /// </summary>
    public static void RegisterSerializers()
    {
        lock (SerializerLock)
        {
            if (_serializersRegistered)
            {
                return;
            }

            BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
            BsonSerializer.RegisterSerializer(new NullableSerializer<Guid>(new GuidSerializer(GuidRepresentation.Standard)));
            _serializersRegistered = true;
        }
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
