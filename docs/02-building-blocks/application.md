# 1. Proyecto `Sales.BuildingBlocks.Application`

## 1.1 Propósito

1.1.1 Reúne lo que necesita la capa de aplicación de cualquier servicio: contratos de CQRS, validación, logging de operaciones, contexto de tenant y de correlación, y la abstracción de caché.

1.1.2 Ubicación: `src/BuildingBlocks/Sales.BuildingBlocks.Application/`. Depende de `Sales.BuildingBlocks.Domain`.

## 1.2 Mapa de archivos

| Carpeta | Archivo | Contenido |
|---|---|---|
| `Messaging` | `Cqrs.cs` | Interfaces de comandos, consultas y handlers |
| `Messaging` | `IEventBus.cs` | Publicación de eventos de integración (agregado en el grupo 3) |
| `Behaviors` | `ValidationBehavior.cs` | Validación automática |
| `Behaviors` | `LoggingBehavior.cs` | Log de cada operación |
| `Tenancy` | `TenantContext.cs` | Tenant de la operación en curso |
| `Tenancy` | `CorrelationContext.cs` | Correlación y nombres de cabeceras |
| `Caching` | `ICacheService.cs` | Caché y construcción de claves |
| `Persistence` | `ITenantDocument.cs` | Marca de los documentos de MongoDB |
| (raíz) | `DependencyInjection.cs` | Registro de todo lo anterior |

## 1.3 CQRS

1.3.1 Se apoya en MediatR 12.5.0.

| Tipo | Uso |
|---|---|
| `ICommand` y `ICommand<T>` | Comandos que modifican datos (escriben en SQL Server) |
| `IQuery<T>` | Consultas que solo leen (modelo de lectura en MongoDB) |
| `ICommandHandler<,>` y `IQueryHandler<,>` | Contratos de los handlers |

1.3.2 Separar los tipos en comandos y consultas permite que el compilador impida usar un comando donde se espera una consulta.

## 1.4 Comportamientos de MediatR

1.4.1 Se ejecutan alrededor de cada comando y consulta, en este orden: primero `LoggingBehavior` y luego `ValidationBehavior`, que queda más cerca del handler.

1.4.2 `ValidationBehavior`: busca todos los validadores de FluentValidation del tipo de petición. Si alguno falla, lanza `ValidationException` con la lista de errores y el handler no se ejecuta. La capa web la convierte en una respuesta 400.

1.4.3 `LoggingBehavior`: registra "Ejecutando", "Completado" con el tiempo en milisegundos, o "Falló" con la excepción.

## 1.5 Contexto de tenant

1.5.1 `ITenantContext`:
- 1.5.1.1 `HasTenant` indica si ya se resolvió.
- 1.5.1.2 `TenantId` devuelve el tenant o lanza `TenantNotResolvedException`. Esta falla es intencionada ("falla cerrada"): es preferible un error a consultar datos sin tenant.

1.5.2 `ITenantContextSetter.Set(Guid)` fija el tenant. Rechaza `Guid.Empty`. Solo lo usan el middleware HTTP y el filtro de mensajes.

1.5.3 `TenantContext` implementa ambas interfaces y se registra con alcance por petición o por mensaje (scoped), de modo que cada operación tiene su propio tenant.

## 1.6 Contexto de correlación

1.6.1 `ICorrelationContext.CorrelationId` identifica una operación a través de servicios y logs. Si nadie lo fija, se genera un valor nuevo.

1.6.2 `HeaderNames` define los nombres usados en HTTP y en las cabeceras de los mensajes: `X-Tenant-Id` y `X-Correlation-Id`.

## 1.7 Caché

1.7.1 `ICacheService` ofrece `GetAsync`, `SetAsync` (con expiración), `RemoveAsync`, `GetVersionAsync` e `IncrementVersionAsync`. Hasta el grupo 7 incluía `RemoveByPrefixAsync`, que se eliminó al corregir una condición de carrera (ver [07-pruebas/correccion-cache.md](../07-pruebas/correccion-cache.md)).

1.7.2 Extensiones:
- 1.7.2.1 `GetOrCreateAsync`: devuelve el valor de la caché, o ejecuta una función para crearlo, lo guarda y lo devuelve.
- 1.7.2.2 `GetOrCreateVersionedAsync`: igual, pero la clave incluye la versión actual del recurso del tenant. Es la forma recomendada para listas que se invalidan con eventos.

1.7.3 `CacheKeys` construye claves que siempre incluyen el tenant, sin guiones (formato `N`):

```csharp
CacheKeys.VersionKey("sample", tenantId, "items");    // sample:<tenant>:items:version  (contador, no expira)
CacheKeys.Versioned("sample", tenantId, "items", 3);  // sample:<tenant>:items:v3       (datos de la versión 3)
CacheKeys.For("sample", tenantId, "items", id);       // sample:<tenant>:items:<id>     (sin versión)
```

1.7.3.1 Para invalidar una lista basta con `IncrementVersionAsync(CacheKeys.VersionKey(...))`, después de actualizar el modelo de lectura.

1.7.4 Como todas las claves incluyen el tenant, una empresa nunca lee la caché de otra.

## 1.8 `IEventBus` (agregado en el grupo 3)

1.8.1 `PublishAsync(evento)` publica un evento de integración sin que la capa de aplicación dependa de MassTransit. La implementación (`MassTransitEventBus`) está en Infrastructure.

1.8.2 Con el outbox activado, el evento se guarda en la base de datos al llamar a `SaveChanges`. Por eso se publica antes de guardar.

## 1.9 `ITenantDocument`

1.9.1 Interfaz con `Id` y `TenantId` para los modelos de lectura que se guardan en MongoDB. `MongoTenantRepository` (en Infrastructure) la exige.

## 1.10 Registro de dependencias

1.10.1 `AddApplicationBuildingBlocks(params Assembly[])` hace lo siguiente:
- 1.10.1.1 Registra MediatR y los handlers de los ensamblados indicados.
- 1.10.1.2 Añade los comportamientos de logging y de validación.
- 1.10.1.3 Registra los validadores de FluentValidation de los ensamblados (incluidos los internos).
- 1.10.1.4 Registra `TenantContext` y `CorrelationContext` con alcance por petición, junto con sus interfaces.

## 1.11 Ejemplo de uso

1.11.1 El comando y el validador reales del servicio plantilla están en `src/Services/Sample/Sales.Sample.Application/Items/CreateSampleItem.cs`. Se explican en [03-servicio-sample/application.md](../03-servicio-sample/application.md).
