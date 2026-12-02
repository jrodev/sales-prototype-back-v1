using MongoDB.Driver;
using Sales.BuildingBlocks.Application.Persistence;
using Sales.BuildingBlocks.Application.Tenancy;

namespace Sales.BuildingBlocks.Infrastructure.Mongo;

/// <summary>
/// Repositorio base de modelos de lectura. TODA operación incluye el filtro por tenant;
/// no existe ningún método que consulte sin tenant.
/// </summary>
public abstract class MongoTenantRepository<TDocument>(IMongoDatabase database, ITenantContext tenantContext)
    where TDocument : class, ITenantDocument
{
    protected abstract string CollectionName { get; }

    protected IMongoCollection<TDocument> Collection => database.GetCollection<TDocument>(CollectionName);

    private FilterDefinition<TDocument> TenantFilter =>
        Builders<TDocument>.Filter.Eq(d => d.TenantId, tenantContext.TenantId);

    protected FilterDefinition<TDocument> WithTenant(FilterDefinition<TDocument> filter) =>
        Builders<TDocument>.Filter.And(TenantFilter, filter);

    public async Task<TDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var filter = WithTenant(Builders<TDocument>.Filter.Eq(d => d.Id, id));
        return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TDocument>> ListAsync(
        FilterDefinition<TDocument>? filter = null,
        CancellationToken cancellationToken = default)
    {
        var effective = filter is null ? TenantFilter : WithTenant(filter);
        return await Collection.Find(effective).ToListAsync(cancellationToken);
    }

    /// <summary>Inserta o reemplaza el documento. Asigna el tenant actual.</summary>
    public async Task UpsertAsync(TDocument document, CancellationToken cancellationToken = default)
    {
        document.TenantId = tenantContext.TenantId;

        var filter = WithTenant(Builders<TDocument>.Filter.Eq(d => d.Id, document.Id));
        await Collection.ReplaceOneAsync(
            filter,
            document,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var filter = WithTenant(Builders<TDocument>.Filter.Eq(d => d.Id, id));
        var result = await Collection.DeleteOneAsync(filter, cancellationToken);
        return result.DeletedCount > 0;
    }
}
