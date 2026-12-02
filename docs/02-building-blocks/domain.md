# 1. Proyecto `Sales.BuildingBlocks.Domain`

## 1.1 Propósito

1.1.1 Contiene las clases base que usarán los dominios de todos los microservicios. No tiene lógica de negocio ni paquetes externos.

1.1.2 Ubicación: `src/BuildingBlocks/Sales.BuildingBlocks.Domain/`.

## 1.2 Tipos

| Tipo | Archivo | Descripción |
|---|---|---|
| `Entity` | `Entity.cs` | Entidad con identificador y regla de igualdad |
| `AggregateRoot` | `AggregateRoot.cs` | Raíz de agregado que acumula eventos de dominio |
| `IDomainEvent` y `DomainEvent` | `IDomainEvent.cs` | Contrato y base de los eventos de dominio |
| `ITenantEntity` | `ITenantEntity.cs` | Marca las entidades que pertenecen a un tenant |
| `TenantAggregateRoot` | `ITenantEntity.cs` | Raíz de agregado que ya incluye `TenantId` |

## 1.3 `Entity`

1.3.1 Propiedad `Id` de tipo `Guid`, generada al crear el objeto, con `protected set` para que solo la entidad (o EF Core) la asigne.

1.3.2 Dos entidades son iguales si tienen el mismo tipo y el mismo `Id`. `GetHashCode` sigue la misma regla.

## 1.4 `AggregateRoot`

1.4.1 Hereda de `Entity` y guarda una lista de eventos de dominio.

1.4.2 `Raise(evento)` (protegido) registra un evento. `DomainEvents` los expone en solo lectura. `ClearDomainEvents()` los limpia después de procesarlos.

## 1.5 Eventos de dominio

1.5.1 `IDomainEvent` exige `EventId` y `OccurredOn`.

1.5.2 `DomainEvent` es un `record` abstracto que asigna ambos valores al crearse: un `Guid` nuevo y la fecha y hora UTC.

1.5.3 El dominio no depende de MediatR. Quien procese los eventos de dominio lo decide la capa de aplicación.

## 1.6 Multi-tenancy en el dominio

1.6.1 `ITenantEntity` declara `Guid TenantId { get; set; }`. El `set` es público a propósito: `TenantDbContext` necesita asignarlo al guardar una entidad nueva.

1.6.2 Toda entidad que implemente `ITenantEntity` recibe de forma automática, en la capa de infraestructura:
- 1.6.2.1 Un filtro global por `TenantId`.
- 1.6.2.2 La asignación del tenant al crearla.
- 1.6.2.3 El rechazo de cualquier intento de cambiar su tenant.

1.6.3 `TenantAggregateRoot` combina `AggregateRoot` e `ITenantEntity`. Es la clase base recomendada para las raíces de agregado de un servicio.

## 1.7 Ejemplo de uso previsto

1.7.1 Así se definiría la entidad de la plantilla del grupo 3:

```csharp
public sealed class SampleItem : TenantAggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public decimal Price { get; private set; }

    public static SampleItem Create(string name, decimal price) =>
        new() { Name = name, Price = price };
}
```
