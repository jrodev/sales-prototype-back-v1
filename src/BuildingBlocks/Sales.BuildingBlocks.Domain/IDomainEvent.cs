namespace Sales.BuildingBlocks.Domain;

/// <summary>Hecho ocurrido dentro del dominio.</summary>
public interface IDomainEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredOn { get; }
}

/// <summary>Base para eventos de dominio.</summary>
public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();

    public DateTimeOffset OccurredOn { get; } = DateTimeOffset.UtcNow;
}
