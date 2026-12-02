namespace Sales.BuildingBlocks.Application.Persistence;

/// <summary>Documento del modelo de lectura (MongoDB) que pertenece a un tenant.</summary>
public interface ITenantDocument
{
    Guid Id { get; set; }

    Guid TenantId { get; set; }
}
