using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.BuildingBlocks.Infrastructure.Mongo;
using Sales.Sample.Application.Abstractions;

namespace Sales.Sample.Infrastructure.Mongo;

internal sealed class SampleItemReadRepository(IMongoDatabase database, ITenantContext tenantContext)
    : MongoTenantRepository<SampleItemReadModel>(database, tenantContext), ISampleItemReadRepository
{
    public const string ItemsCollectionName = "sample_items";

    static SampleItemReadRepository()
    {
        // El precio se guarda como Decimal128 para poder compararlo y ordenarlo en MongoDB.
        if (!BsonClassMap.IsClassMapRegistered(typeof(SampleItemReadModel)))
        {
            BsonClassMap.RegisterClassMap<SampleItemReadModel>(map =>
            {
                map.AutoMap();
                map.MapProperty(x => x.Price).SetSerializer(new DecimalSerializer(BsonType.Decimal128));
            });
        }
    }

    protected override string CollectionName => ItemsCollectionName;

    public async Task<IReadOnlyList<SampleItemReadModel>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await ListAsync(filter: null, cancellationToken);
}
