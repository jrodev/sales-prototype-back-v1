using MassTransit;
using Sales.BuildingBlocks.Application.Caching;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.Sample.Application.Abstractions;
using Sales.Sample.Application.Items;
using Sales.Sample.Contracts;

namespace Sales.Sample.Infrastructure.Messaging;

/// <summary>
/// Actualiza el modelo de lectura (MongoDB) cuando se crea un ítem e invalida la caché del tenant.
/// Es idempotente: reprocesar el mismo evento deja el mismo resultado (upsert).
/// El tenant ya fue restaurado desde las cabeceras por <c>TenantConsumeFilter</c>.
/// </summary>
public sealed class SampleItemCreatedConsumer(
    ISampleItemReadRepository repository,
    ICacheService cache,
    ITenantContext tenant) : IConsumer<SampleItemCreated>
{
    public async Task Consume(ConsumeContext<SampleItemCreated> context)
    {
        var message = context.Message;

        if (message.TenantId != tenant.TenantId)
        {
            throw new InvalidOperationException(
                "El tenant del evento no coincide con el de la cabecera del mensaje.");
        }

        await repository.UpsertAsync(
            new SampleItemReadModel
            {
                Id = message.ItemId,
                Name = message.Name,
                Price = message.Price,
                CreatedOn = message.OccurredOn,
            },
            context.CancellationToken);

        await cache.RemoveByPrefixAsync(
            CacheKeys.PrefixFor(GetSampleItemsHandler.Service, tenant.TenantId, GetSampleItemsHandler.Resource),
            context.CancellationToken);
    }
}
