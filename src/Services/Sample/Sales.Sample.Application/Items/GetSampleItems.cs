using Sales.BuildingBlocks.Application.Caching;
using Sales.BuildingBlocks.Application.Messaging;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.Sample.Application.Abstractions;

namespace Sales.Sample.Application.Items;

public sealed record SampleItemDto(Guid Id, string Name, decimal Price, DateTimeOffset CreatedOn);

/// <summary>Consulta: lista los ítems del tenant actual desde el modelo de lectura, con caché.</summary>
public sealed record GetSampleItems : IQuery<IReadOnlyList<SampleItemDto>>;

public sealed class GetSampleItemsHandler(
    ISampleItemReadRepository repository,
    ICacheService cache,
    ITenantContext tenant) : IQueryHandler<GetSampleItems, IReadOnlyList<SampleItemDto>>
{
    public const string Service = "sample";
    public const string Resource = "items";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public async Task<IReadOnlyList<SampleItemDto>> Handle(GetSampleItems query, CancellationToken cancellationToken)
    {
        // La clave incluye la versión del recurso del tenant; el consumidor la incrementa al cambiar los datos.
        return await cache.GetOrCreateVersionedAsync(
            Service,
            tenant.TenantId,
            Resource,
            async ct =>
            {
                var documents = await repository.GetAllAsync(ct);
                return documents
                    .OrderBy(d => d.CreatedOn)
                    .Select(d => new SampleItemDto(d.Id, d.Name, d.Price, d.CreatedOn))
                    .ToList();
            },
            CacheDuration,
            cancellationToken: cancellationToken);
    }
}
