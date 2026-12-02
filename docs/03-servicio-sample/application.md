# 1. Dominio, contratos y aplicación de `Sample`

## 1.1 `Sales.Sample.Domain`

1.1.1 Entidad `SampleItem`, que hereda de `TenantAggregateRoot` (por tanto tiene `Id` y `TenantId`).

| Propiedad | Tipo | Regla |
|---|---|---|
| `Name` | `string` | Obligatorio, máximo 200 caracteres (`NameMaxLength`), se guarda sin espacios al inicio ni al final |
| `Price` | `decimal` | No puede ser negativo |
| `CreatedOn` | `DateTimeOffset` | Fecha y hora UTC de creación |

1.1.2 Se crea solo con `SampleItem.Create(nombre, precio)`. Las propiedades tienen `private set` y el constructor sin parámetros es privado (lo usa EF Core). Así la entidad no puede quedar en un estado inválido desde fuera.

1.1.3 `Create` no asigna `TenantId`: lo hace `TenantDbContext` al guardar.

## 1.2 `Sales.Sample.Contracts`

1.2.1 Evento de integración `SampleItemCreated`, un `record` inmutable:

| Campo | Contenido |
|---|---|
| `EventId` | Identificador único del evento |
| `OccurredOn` | Momento de la creación, en UTC |
| `TenantId` | Tenant dueño del ítem |
| `ItemId`, `Name`, `Price` | Datos del ítem |

1.2.2 El proyecto no tiene dependencias, para que otros servicios puedan referenciarlo sin arrastrar el resto de `Sample`.

1.2.3 El `TenantId` viaja dos veces: en el cuerpo y en la cabecera `X-Tenant-Id`. El consumidor comprueba que coincidan.

## 1.3 Comando `CreateSampleItem`

1.3.1 Archivo: `Sales.Sample.Application/Items/CreateSampleItem.cs`.

```csharp
public sealed record CreateSampleItem(string Name, decimal Price) : ICommand<Guid>;
```

1.3.2 **Validador** (se ejecuta antes del handler por `ValidationBehavior`): `Name` no vacío y de 200 caracteres como máximo, y `Price` mayor o igual a cero. Si falla, la API responde 400.

1.3.3 **Handler**, en este orden:
1. Crea el `SampleItem` y lo agrega al repositorio de escritura.
2. Publica `SampleItemCreated` con `IEventBus`.
3. Llama a `SaveChangesAsync`, que guarda el ítem y el evento (outbox) en la misma transacción.
4. Devuelve el `Id` del ítem.

1.3.4 El orden 2 antes de 3 es obligatorio: con el outbox, `Publish` no envía nada a RabbitMQ, solo deja el mensaje preparado para que `SaveChanges` lo guarde.

## 1.4 Consulta `GetSampleItems`

1.4.1 Archivo: `Sales.Sample.Application/Items/GetSampleItems.cs`. Devuelve una lista de `SampleItemDto(Id, Name, Price, CreatedOn)` ordenada por fecha de creación.

1.4.2 Pasos:
1. Lee la versión de la lista del tenant (`sample:{tenantId}:items:version`) y construye la clave `sample:{tenantId}:items:v{versión}`.
2. Si está en Redis, devuelve la lista guardada.
3. Si no, lee el modelo de lectura desde MongoDB, la guarda en Redis durante 5 minutos y la devuelve.

1.4.2.1 Hasta el grupo 7 la clave no tenía versión. Se agregó para corregir una condición de carrera, ver [07-pruebas/correccion-cache.md](../07-pruebas/correccion-cache.md).

1.4.3 La consulta nunca usa EF Core ni SQL Server, según el diseño 1.7.4.

## 1.5 Abstracciones

| Tipo | Uso | Implementación (Infrastructure) |
|---|---|---|
| `ISampleItemWriteRepository` | `Add` y `SaveChangesAsync` | `SampleItemWriteRepository` (EF Core) |
| `ISampleItemReadRepository` | `GetAllAsync` y `UpsertAsync` | `SampleItemReadRepository` (MongoDB) |
| `SampleItemReadModel` | Documento del modelo de lectura (`ITenantDocument`) | Colección `sample_items` |

1.5.1 La capa de aplicación define las interfaces y no conoce EF Core, MongoDB ni MassTransit.

## 1.6 `SampleApplicationMarker`

1.6.1 Clase vacía cuyo ensamblado se pasa a `AddApplicationBuildingBlocks` para registrar los handlers y validadores de este proyecto.
