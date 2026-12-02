# 1. Grupo 3: servicio plantilla `Sample`

## 1.1 Objetivo

1.1.1 Construir un microservicio completo y pequeño que use todos los BuildingBlocks y demuestre el flujo CQRS de punta a punta: comando, evento, actualización del modelo de lectura y consulta. Sirve de plantilla para los servicios reales (Identity, Catalog, etc.).

1.1.2 Cumple, en la parte de código, los requisitos 1.4.1.2, 1.4.1.5, 1.4.3, 1.4.4.1 a 1.4.4.3, 1.4.4.5, 1.4.5.2, 1.4.5.4, 1.4.6.3 y 1.4.6.4 del Spec 0.

## 1.2 Tareas realizadas

| Tarea | Descripción | Estado |
|---|---|---|
| 3.1 | `Sales.Sample.Domain` con `SampleItem` | Completada |
| 3.2 | `Sales.Sample.Contracts` con `SampleItemCreated` | Completada |
| 3.3.1 | Comando `CreateSampleItem` con validador y handler | Completada |
| 3.3.2 | Consulta `GetSampleItems` con caché | Completada |
| 3.3.3 | Interfaces de repositorio de escritura y lectura | Completada |
| 3.4.1 | `DbContext` con `WriteConnection` y `ReadConnection`, y migración inicial | Completada |
| 3.4.2 | Migraciones automáticas al iniciar | Completada |
| 3.4.3 | Repositorio de lectura en MongoDB | Completada |
| 3.4.4 | Consumidor que actualiza MongoDB e invalida la caché | Completada |
| 3.5 | API con `POST` y `GET /api/sample/items` | Completada |

## 1.3 Proyectos

| Proyecto | Depende de | Documento |
|---|---|---|
| `Sales.Sample.Domain` | BuildingBlocks.Domain | [application.md](application.md), 1.1 |
| `Sales.Sample.Contracts` | Nada | [application.md](application.md), 1.2 |
| `Sales.Sample.Application` | Domain, Contracts, BuildingBlocks.Application | [application.md](application.md) |
| `Sales.Sample.Infrastructure` | Application, BuildingBlocks.Infrastructure | [infrastructure.md](infrastructure.md) |
| `Sales.Sample.Api` | Application, Infrastructure, BuildingBlocks.Web | [api.md](api.md) |

1.3.1 Ubicación: `src/Services/Sample/`. En la solución están en la carpeta `Services/Sample`.

## 1.4 Flujo completo

```mermaid
sequenceDiagram
    participant C as Cliente
    participant API as Sample.Api
    participant H as CreateSampleItemHandler
    participant SQL as SQL Server
    participant MQ as RabbitMQ
    participant CO as SampleItemCreatedConsumer
    participant M as MongoDB
    participant R as Redis
    C->>API: POST /api/sample/items (X-Tenant-Id)
    API->>H: CreateSampleItem
    H->>SQL: SampleItems + OutboxMessage (una transacción)
    API-->>C: 201 Created
    SQL-->>MQ: el outbox publica SampleItemCreated
    MQ->>CO: entrega con cabeceras de tenant
    CO->>M: upsert en sample_items
    CO->>R: INCR sample:{tenant}:items:version
    C->>API: GET /api/sample/items
    API->>R: busca en caché
    API->>M: si no está, lee y guarda en caché
    API-->>C: 200 con la lista
```

## 1.5 Cambios en los BuildingBlocks

1.5.1 Se agregó `IEventBus` en `BuildingBlocks.Application` y su implementación `MassTransitEventBus` en `BuildingBlocks.Infrastructure`. `AddMessaging` la registra. Así la capa de aplicación publica eventos sin depender de MassTransit. La documentación del grupo 2 se actualizó.

## 1.6 Herramienta añadida al repositorio

1.6.1 `dotnet-ef` 9.0.23 como herramienta local (`.config/dotnet-tools.json`). En la otra laptop se instala con:

```powershell
dotnet tool restore
```

## 1.7 Verificación realizada

1.7.1 Compilación de la solución completa (9 proyectos): 0 errores y 0 advertencias.

1.7.2 Generación de la migración `InitialCreate`: correcta. Se revisó que cree las tablas `SampleItems`, `InboxState`, `OutboxState` y `OutboxMessage`, y el índice `IX_SampleItems_TenantId`.

## 1.8 Qué NO se ha verificado

1.8.1 El servicio no se ha ejecutado. No hay todavía SQL Server, MongoDB, Redis ni RabbitMQ levantados (llegan en el grupo 5). Sin ellos, el servicio agota los reintentos de arranque y se detiene.

1.8.1.1 **Actualización del grupo 6:** el servicio se ejecutó y los cinco puntos siguientes quedaron comprobados. El nombre de la cola es `sample-sample-item-created`. Además se encontró y corrigió un error de serialización de `Guid` en MongoDB. Ver [06-punto-de-control-local](../06-punto-de-control-local/README.md), 1.6 y 1.8.

1.8.2 Puntos que se comprueban en el grupo 6:
- 1.8.2.1 Que `POST` guarde el ítem y el mensaje del outbox en la misma transacción.
- 1.8.2.2 Que los filtros de publicación escriban las cabeceras de tenant y correlación también cuando el mensaje pasa por el outbox. Es la suposición más importante sin comprobar del diseño.
- 1.8.2.3 Que el consumidor actualice MongoDB y que el `GET` devuelva el ítem.
- 1.8.2.4 Que otro tenant no vea el ítem y que la petición sin tenant devuelva 400.
- 1.8.2.5 El nombre real de la cola del consumidor.

## 1.9 Problemas encontrados y cómo se resolvieron

| Problema | Causa | Solución |
|---|---|---|
| Error CS0108 en `SampleItemReadRepository` | La constante `Collection` ocultaba la propiedad `Collection` de la clase base | Se renombró a `ItemsCollectionName` |
| Error CS0104 en `Program.cs` | Dos clases `DependencyInjection` en espacios de nombres distintos | La de Infrastructure se renombró a `SampleInfrastructureExtensions` |

## 1.10 Cómo crear un servicio nuevo a partir de esta plantilla

1.10.1 Copiar `src/Services/Sample` con el nombre del servicio y renombrar proyectos y espacios de nombres.

1.10.2 Reemplazar `SampleItem` por las entidades reales, heredando de `TenantAggregateRoot`.

1.10.3 Mantener el orden de `OnModelCreating`: configuraciones, tablas de MassTransit y al final `base.OnModelCreating`.

1.10.4 Borrar las migraciones copiadas y generar una nueva `InitialCreate`.

1.10.5 Definir un nombre de servicio propio (`ServiceName`) para el prefijo de las colas y de las claves de caché.

1.10.6 Agregar los proyectos a `Sales.sln` y la ruta en el Gateway (grupo 4).

## 1.11 Documentos de este grupo

1.11.1 [Dominio, contratos y aplicación](application.md), [Infraestructura](infrastructure.md) y [API](api.md).
