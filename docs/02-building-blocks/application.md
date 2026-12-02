# 1. Proyecto `Sales.BuildingBlocks.Application`

## 1.1 Propósito

1.1.1 Reúne lo que necesita la capa de aplicación de cualquier servicio: contratos de CQRS, validación, logging de operaciones, contexto de tenant y de correlación, y la abstracción de caché.

1.1.2 Ubicación: `src/BuildingBlocks/Sales.BuildingBlocks.Application/`. Depende de `Sales.BuildingBlocks.Domain`.

## 1.2 Mapa de archivos

| Carpeta | Archivo | Contenido |
|---|---|---|
| `Messaging` | `Cqrs.cs` | Interfaces de comandos, consultas y handlers |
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

1.7.1 `ICacheService` ofrece `GetAsync`, `SetAsync` (con expiración), `RemoveAsync` y `RemoveByPrefixAsync`.

1.7.2 `GetOrCreateAsync` (método de extensión): devuelve el valor de la caché, o ejecuta una función para crearlo, lo guarda y lo devuelve.

1.7.3 `CacheKeys` construye claves con el formato `{servicio}:{tenantId}:{recurso}[:{id}]`. El tenant se escribe sin guiones (formato `N`).

```csharp
var key    = CacheKeys.For("sample", tenantId, "items");        // sample:<tenant>:items
var prefix = CacheKeys.PrefixFor("sample", tenantId, "items");  // para invalidar
```

1.7.4 Como todas las claves incluyen el tenant, una empresa nunca lee la caché de otra.

## 1.8 `ITenantDocument`

1.8.1 Interfaz con `Id` y `TenantId` para los modelos de lectura que se guardan en MongoDB. `MongoTenantRepository` (en Infrastructure) la exige.

## 1.9 Registro de dependencias

1.9.1 `AddApplicationBuildingBlocks(params Assembly[])` hace lo siguiente:
- 1.9.1.1 Registra MediatR y los handlers de los ensamblados indicados.
- 1.9.1.2 Añade los comportamientos de logging y de validación.
- 1.9.1.3 Registra los validadores de FluentValidation de los ensamblados (incluidos los internos).
- 1.9.1.4 Registra `TenantContext` y `CorrelationContext` con alcance por petición, junto con sus interfaces.

## 1.10 Ejemplo de uso previsto

1.10.1 Comando y validador de la plantilla (se implementan en el grupo 3):

```csharp
public sealed record CreateSampleItem(string Name, decimal Price) : ICommand<Guid>;

public sealed class CreateSampleItemValidator : AbstractValidator<CreateSampleItem>
{
    public CreateSampleItemValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
    }
}
```
