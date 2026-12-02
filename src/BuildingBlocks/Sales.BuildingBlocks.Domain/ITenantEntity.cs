namespace Sales.BuildingBlocks.Domain;

/// <summary>
/// Marca las entidades que pertenecen a un tenant. El contexto de datos filtra por
/// <see cref="TenantId"/> y lo asigna automáticamente al guardar.
/// </summary>
public interface ITenantEntity
{
    Guid TenantId { get; set; }
}

/// <summary>Raíz de agregado que pertenece a un tenant.</summary>
public abstract class TenantAggregateRoot : AggregateRoot, ITenantEntity
{
    public Guid TenantId { get; set; }
}
