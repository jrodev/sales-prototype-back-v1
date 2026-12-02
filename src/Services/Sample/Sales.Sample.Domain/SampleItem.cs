using Sales.BuildingBlocks.Domain;

namespace Sales.Sample.Domain;

/// <summary>Ítem de ejemplo de un tenant. Sirve de referencia para las entidades de los servicios reales.</summary>
public sealed class SampleItem : TenantAggregateRoot
{
    public const int NameMaxLength = 200;

    // Constructor sin parámetros para EF Core.
    private SampleItem()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public decimal Price { get; private set; }

    public DateTimeOffset CreatedOn { get; private set; }

    public static SampleItem Create(string name, decimal price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(price);

        return new SampleItem
        {
            Name = name.Trim(),
            Price = price,
            CreatedOn = DateTimeOffset.UtcNow,
        };
    }
}
