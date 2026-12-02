# 1. Proyecto `Sales.BuildingBlocks.Web`

## 1.1 Propósito

1.1.1 Lo común de las APIs ASP.NET Core: resolución de tenant y correlación, manejo de errores, logs estructurados, trazas, métricas y health checks.

1.1.2 Ubicación: `src/BuildingBlocks/Sales.BuildingBlocks.Web/`. Usa `Microsoft.AspNetCore.App` como referencia de framework y depende de `Sales.BuildingBlocks.Application`.

## 1.2 Mapa de archivos

| Carpeta | Archivo | Contenido |
|---|---|---|
| `Middleware` | `CorrelationMiddleware.cs` | Identificador de correlación |
| `Middleware` | `TenantMiddleware.cs` | Resolución del tenant |
| `Errors` | `GlobalExceptionHandler.cs` | Respuestas ProblemDetails |
| `Observability` | `ObservabilityExtensions.cs` | Serilog y OpenTelemetry |
| `Health` | `HealthCheckExtensions.cs` | Health checks y sus rutas |
| (raíz) | `WebBuildingBlocksExtensions.cs` | `AddWebBuildingBlocks` y `UseWebBuildingBlocks` |

## 1.3 Orden de los middlewares

1.3.1 `UseWebBuildingBlocks()` agrega, en este orden:

1. `UseExceptionHandler()`: captura los errores de todo lo que viene después.
2. `CorrelationMiddleware`.
3. `TenantMiddleware`.

1.3.2 Se llama antes de mapear los endpoints. `AddWebBuildingBlocks()` registra antes `AddProblemDetails` y `GlobalExceptionHandler`.

## 1.4 `CorrelationMiddleware`

1.4.1 Lee la cabecera `X-Correlation-Id`. Si falta, está vacía o supera los 100 caracteres, genera un valor nuevo.

1.4.2 Lo guarda en `ICorrelationContext`, lo devuelve en la cabecera de la respuesta y lo agrega como propiedad `CorrelationId` a todos los logs de la petición.

## 1.5 `TenantMiddleware`

1.5.1 Lee la cabecera `X-Tenant-Id`, exige que sea un GUID válido y distinto de vacío, y lo guarda en el contexto de tenant. Agrega la propiedad `TenantId` a los logs.

1.5.2 Si el tenant falta o no es válido, responde 400 con ProblemDetails y no ejecuta el resto de la petición.

1.5.3 Las rutas que empiezan con `/health` están exentas, para que los orquestadores y el balanceador comprueben la salud sin tenant.

1.5.4 Este mecanismo es provisional. Mientras el tenant venga de una cabecera sin firmar, cualquier cliente podría enviar el tenant que quiera. Por eso los servicios solo deben ser accesibles por el Gateway dentro de la red de Docker. El Spec 1 lo reemplaza por el claim `tenant_id` del JWT.

## 1.6 `GlobalExceptionHandler`

| Excepción | Respuesta |
|---|---|
| `ValidationException` (FluentValidation) | 400 con la lista de errores agrupados por campo |
| `TenantNotResolvedException` | 400 "Tenant no válido" |
| Cualquier otra | 500 con un mensaje genérico. El detalle del error se registra en el log y no se envía al cliente |

1.6.1 Todas las respuestas siguen el formato ProblemDetails (RFC 7807).

## 1.7 Observabilidad

1.7.1 `AddSalesObservability(serviceName)` configura:

| Elemento | Detalle |
|---|---|
| Logs | Serilog con salida JSON (formato compacto) a la consola. Lee su nivel y filtros desde la configuración. Cada línea incluye `Service`, y `TenantId` y `CorrelationId` cuando existen |
| Trazas | ASP.NET Core, HttpClient y MassTransit. Las rutas `/health` se excluyen para no llenar las trazas |
| Métricas | ASP.NET Core, HttpClient y runtime de .NET |
| Exportación | Por OTLP, solo si existe la variable `OTEL_EXPORTER_OTLP_ENDPOINT`. En el grupo 5 apuntará al panel Aspire Dashboard |

1.7.2 No se incluyen trazas automáticas de EF Core ni de Redis, porque sus paquetes de OpenTelemetry solo existen en versión beta.

## 1.8 Health checks

1.8.1 `AddSalesHealthChecks(configuración)` registra las dependencias solo si existe su cadena de conexión:

| Dependencia | Cadena de conexión |
|---|---|
| SQL Server | `ConnectionStrings:WriteConnection` |
| MongoDB | `ConnectionStrings:Mongo` |
| Redis | `ConnectionStrings:Redis` |
| RabbitMQ | Lo registra MassTransit automáticamente |

1.8.2 `MapSalesHealthChecks()` expone dos rutas:

| Ruta | Qué comprueba | Uso |
|---|---|---|
| `/health/live` | Solo que el proceso responde | Saber si hay que reiniciar el contenedor |
| `/health/ready` | Todas las dependencias | El Gateway la usa para retirar instancias con fallos |

## 1.9 Pendiente de verificar en ejecución

1.9.1 Falta comprobar con una API real: el orden de los middlewares, el 400 sin tenant, el formato de los logs y las respuestas de `/health/ready` con cada dependencia caída. Se hace en los grupos 3, 4 y 6.
