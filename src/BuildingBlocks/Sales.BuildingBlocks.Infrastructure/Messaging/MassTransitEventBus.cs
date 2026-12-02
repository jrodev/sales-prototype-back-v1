using MassTransit;
using Sales.BuildingBlocks.Application.Messaging;

namespace Sales.BuildingBlocks.Infrastructure.Messaging;

/// <summary>Implementación de <see cref="IEventBus"/> sobre MassTransit (usa el outbox si está configurado).</summary>
public sealed class MassTransitEventBus(IPublishEndpoint publishEndpoint) : IEventBus
{
    public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : class =>
        publishEndpoint.Publish(integrationEvent, cancellationToken);
}
