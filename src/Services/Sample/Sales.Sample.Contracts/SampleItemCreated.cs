namespace Sales.Sample.Contracts;

/// <summary>Evento de integración: se creó un ítem de ejemplo.</summary>
/// <param name="EventId">Identificador único del evento.</param>
/// <param name="OccurredOn">Momento en que ocurrió, en UTC.</param>
/// <param name="TenantId">Tenant al que pertenece el ítem.</param>
/// <param name="ItemId">Identificador del ítem creado.</param>
/// <param name="Name">Nombre del ítem.</param>
/// <param name="Price">Precio del ítem.</param>
public sealed record SampleItemCreated(
    Guid EventId,
    DateTimeOffset OccurredOn,
    Guid TenantId,
    Guid ItemId,
    string Name,
    decimal Price);
