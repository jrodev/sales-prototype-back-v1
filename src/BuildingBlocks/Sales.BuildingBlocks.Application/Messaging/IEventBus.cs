namespace Sales.BuildingBlocks.Application.Messaging;

/// <summary>
/// Publica eventos de integración hacia otros servicios. Con el outbox transaccional activado,
/// el evento se guarda en la base de datos al llamar a <c>SaveChanges</c> y se envía al broker después.
/// Por eso se debe publicar ANTES de guardar los cambios.
/// </summary>
public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : class;
}
