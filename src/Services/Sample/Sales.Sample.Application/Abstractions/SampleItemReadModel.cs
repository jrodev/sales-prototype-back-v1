using Sales.BuildingBlocks.Application.Persistence;

namespace Sales.Sample.Application.Abstractions;

/// <summary>Modelo de lectura de un ítem. Se guarda en MongoDB y se actualiza al consumir <c>SampleItemCreated</c>.</summary>
public sealed class SampleItemReadModel : ITenantDocument
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public DateTimeOffset CreatedOn { get; set; }
}
