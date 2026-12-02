# 1. Proyecto `Sales.BuildingBlocks.Infrastructure`

## 1.1 Propósito

1.1.1 Implementaciones técnicas reutilizables: contexto de EF Core multi-tenant, caché en Redis, repositorio base de MongoDB y configuración de MassTransit con RabbitMQ.

1.1.2 Ubicación: `src/BuildingBlocks/Sales.BuildingBlocks.Infrastructure/`. Depende de `Sales.BuildingBlocks.Application`.

## 1.2 Mapa de archivos

| Carpeta | Archivo | Contenido |
|---|---|---|
| `Persistence` | `TenantDbContext.cs` | Contexto base de EF Core con aislamiento por tenant |
| `Caching` | `RedisCacheService.cs` | Implementación de `ICacheService` |
| `Caching` | `RedisServiceCollectionExtensions.cs` | `AddRedisCache` |
| `Mongo` | `MongoTenantRepository.cs` | Repositorio base por tenant |
| `Mongo` | `MongoServiceCollectionExtensions.cs` | `AddMongo` y creación de índice por tenant |
| `Messaging` | `MessagingServiceCollectionExtensions.cs` | `AddMessaging<TDbContext>` |
| `Messaging` | `TenantMessageFilters.cs` | Filtros de publicación y consumo |
| `Messaging` | `MassTransitEventBus.cs` | Implementación de `IEventBus`; `AddMessaging` la registra (agregado en el grupo 3) |

## 1.3 `TenantDbContext` (SQL Server con EF Core)

1.3.1 Clase abstracta de la que heredará el contexto de cada servicio. Recibe las opciones de EF Core y el `ITenantContext`.

1.3.2 **Filtro global.** Para cada entidad raíz que implemente `ITenantEntity` aplica `TenantId == tenant actual` y crea un índice sobre `TenantId`. EF evalúa el filtro en cada consulta, porque lee la propiedad `CurrentTenantId` del contexto. Las entidades derivadas heredan el filtro de su raíz.

1.3.3 **Al guardar** (`SaveChanges` y `SaveChangesAsync`):

| Estado de la entidad | Regla |
|---|---|
| Nueva | Se le asigna el tenant actual. Si ya traía otro tenant, se lanza un error |
| Modificada o eliminada | Se lanza un error si pertenecía a otro tenant o si se intentó cambiar su `TenantId` |

1.3.4 **Falla cerrada.** Si no hay tenant resuelto, `TenantId` lanza `TenantNotResolvedException`, por lo que ninguna consulta o escritura de una entidad de tenant puede ejecutarse sin él. Las migraciones no evalúan los filtros y se pueden aplicar sin tenant.

1.3.5 **Regla de uso.** La clase derivada debe llamar a `base.OnModelCreating(modelBuilder)` después de configurar sus entidades, porque el filtro se aplica sobre las entidades ya registradas en el modelo.

1.3.6 Las tablas de MassTransit (outbox e inbox) no implementan `ITenantEntity`, así que el filtro no las afecta.

## 1.4 Redis

1.4.1 `AddRedisCache(IConfiguration)` lee `ConnectionStrings:Redis`, crea un `IConnectionMultiplexer` único y registra `ICacheService`. Usa `AbortOnConnectFail = false`, de modo que el servicio arranca aunque Redis aún no responda y se reconecta solo.

1.4.2 `RedisCacheService`:

| Método | Comportamiento |
|---|---|
| `GetAsync` | Lee el texto de la clave y lo deserializa desde JSON |
| `SetAsync` | Serializa a JSON y guarda con expiración |
| `RemoveAsync` | Borra una clave |
| `GetVersionAsync` | Lee el contador de versión (`GET`); 0 si no existe |
| `IncrementVersionAsync` | Incrementa el contador de forma atómica (`INCR`) |

1.4.3 **Cambio del grupo 7.** `RemoveByPrefixAsync`, que buscaba claves con `SCAN` y las borraba, se reemplazó por la invalidación con versión. Eliminó una condición de carrera y el recorrido del espacio de claves. Ver [07-pruebas/correccion-cache.md](../07-pruebas/correccion-cache.md).

1.4.4 Los contadores de versión no tienen expiración. Redis se configura con `volatile-lru`, para que al llenarse la memoria solo expulse los datos con expiración y nunca los contadores.

## 1.5 MongoDB

1.5.1 `AddMongo(IConfiguration)` lee `ConnectionStrings:Mongo` y `Mongo:Database`, y registra `IMongoClient` e `IMongoDatabase` como únicos.

1.5.2 `MongoTenantRepository<TDocument>` es la clase base de los repositorios de lectura. `TDocument` debe implementar `ITenantDocument`.

| Método | Comportamiento |
|---|---|
| `GetByIdAsync` | Busca por `Id` dentro del tenant actual |
| `ListAsync` | Lista los documentos del tenant, con filtro opcional que se combina con el del tenant |
| `UpsertAsync` | Asigna el tenant actual al documento y lo inserta o reemplaza dentro de ese tenant |
| `DeleteAsync` | Borra por `Id` dentro del tenant |

1.5.3 No existe ningún método que consulte sin el filtro de tenant. Una clase derivada que necesite consultas propias debe usar `WithTenant(filtro)`.

1.5.4 `EnsureTenantIndexAsync` crea un índice sobre `TenantId` en la colección.

1.5.5 Cada repositorio concreto define `CollectionName`.

1.5.6 **Serialización de `Guid` (corregido en el grupo 6).** El driver 3.x de MongoDB no guarda ni filtra por `Guid` si no se declara su representación, y lanza `GuidSerializer cannot serialize a Guid when GuidRepresentation is Unspecified`. `AddMongo` llama a `RegisterSerializers()`, que registra una sola vez para todo el proceso `GuidSerializer(GuidRepresentation.Standard)` (UUID, subtipo binario 4), también para `Guid?`. El fallo se descubrió al ejecutar por primera vez la plataforma, ver [06-punto-de-control-local](../06-punto-de-control-local/README.md), 1.6.

## 1.6 Mensajería con MassTransit y RabbitMQ

1.6.1 `AddMessaging<TDbContext>(configuración, nombreDelServicio, ensamblados...)` configura el bus del servicio. Lee `RabbitMq:Host`, `RabbitMq:Port` (por defecto 5672; agregado en el grupo 7 para las pruebas con Testcontainers), `RabbitMq:VirtualHost` (por defecto `/`), `RabbitMq:Username` y `RabbitMq:Password` (por defecto `guest`).

1.6.2 Qué configura:

| Elemento | Detalle |
|---|---|
| Nombres de colas | Formato kebab-case con el prefijo del servicio |
| Consumidores | Registra los de los ensamblados indicados |
| Outbox transaccional | El evento se guarda en SQL Server en la misma transacción que los datos y un proceso lo publica después. Evita perder eventos si RabbitMQ está caído |
| Inbox | Registra los mensajes ya procesados, para ignorar duplicados (idempotencia). Ventana de detección de duplicados: 30 minutos |
| Reintentos | Exponencial: 5 intentos, entre 1 y 30 segundos |
| Cola de errores | Agotados los reintentos, el mensaje pasa a la cola `<endpoint>_error` |
| Filtro de publicación | `TenantPublishFilter` |
| Filtro de consumo | `TenantConsumeFilter` |

1.6.3 Orden en cada cola de recepción: primero el reintento y después el inbox y outbox de EF Core.

1.6.4 El contexto del servicio (`TDbContext`) debe mapear las tablas de MassTransit en `OnModelCreating`:

```csharp
modelBuilder.AddInboxStateEntity();
modelBuilder.AddOutboxMessageEntity();
modelBuilder.AddOutboxStateEntity();
```

## 1.7 Propagación de tenant y correlación

1.7.1 `TenantPublishFilter<T>`: al publicar, escribe en las cabeceras del mensaje el tenant (si hay uno resuelto) y el identificador de correlación.

1.7.2 `TenantConsumeFilter<T>`: al consumir, lee las cabeceras y fija el tenant y la correlación antes de ejecutar el consumidor. Además agrega ambos valores al ámbito de log.

1.7.3 Si el mensaje no trae un `X-Tenant-Id` que sea un GUID válido y distinto de vacío, el filtro lanza un error. El mensaje sigue entonces la política de reintentos y termina en la cola de errores, y nunca se procesa sin tenant.

1.7.4 Para el identificador de correlación, si no hay cabecera, usa `CorrelationId`, `MessageId` o un valor nuevo, en ese orden.

```mermaid
sequenceDiagram
    participant API as API (petición con tenant)
    participant Pub as TenantPublishFilter
    participant MQ as RabbitMQ
    participant Con as TenantConsumeFilter
    participant H as Consumidor
    API->>Pub: publica el evento
    Pub->>MQ: mensaje con cabeceras X-Tenant-Id y X-Correlation-Id
    MQ->>Con: entrega
    Con->>Con: fija tenant y correlación
    Con->>H: ejecuta el consumidor
```

## 1.8 Pendiente de verificar en ejecución

1.8.1 Todo este proyecto compila, pero ninguna pieza se ha ejecutado contra los servicios reales. Los grupos 6 y 7 cubren esa verificación. En particular: aislamiento de tenant en SQL y Mongo, funcionamiento del outbox y del inbox, y la llegada de las cabeceras hasta el consumidor.
