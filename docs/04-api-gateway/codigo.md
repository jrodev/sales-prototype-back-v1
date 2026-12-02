# 1. Código del Gateway

## 1.1 Proyecto

1.1.1 `src/Gateway/Sales.Gateway/`, proyecto web (`Microsoft.NET.Sdk.Web`).

1.1.2 Dependencias:

| Dependencia | Motivo |
|---|---|
| `Yarp.ReverseProxy` 2.3.0 | Proxy inverso, balanceo y health checks |
| `Sales.BuildingBlocks.Web` | Solo observabilidad (Serilog y OpenTelemetry) y health checks propios |

1.1.3 El Gateway no usa la capa de aplicación, ni MediatR, ni bases de datos.

## 1.2 Archivos

| Archivo | Contenido |
|---|---|
| `Program.cs` | Arranque: observabilidad, health checks, YARP y resolver DNS |
| `GatewayCorrelationMiddleware.cs` | Garantiza el identificador de correlación |
| `appsettings.json` y `appsettings.Development.json` | Rutas y clústeres, ver [configuración](configuracion.md) |

## 1.3 `Program.cs`

1.3.1 Orden de arranque:
1. `AddSalesObservability("gateway")`: logs JSON con `Service = gateway`, trazas y métricas.
2. `AddSalesHealthChecks`: como el Gateway no tiene cadenas de conexión, solo registra el check `self`.
3. `AddReverseProxy().LoadFromConfig(...)`: carga rutas y clústeres desde la sección `ReverseProxy`.
4. Si `Gateway:UseDnsDestinationResolver` es verdadero, agrega el resolver DNS (IPv4, refresco configurable).

1.3.2 Orden de la tubería de peticiones:
1. `GatewayCorrelationMiddleware`.
2. `/health/live` y `/health/ready` del propio Gateway.
3. `MapReverseProxy()`: reenvía el resto a los servicios.

## 1.4 `GatewayCorrelationMiddleware`

1.4.1 Si la petición trae `X-Correlation-Id` válido (no vacío, 100 caracteres como máximo), lo conserva. Si no, genera uno nuevo.

1.4.2 Escribe el valor en las cabeceras de la petición. YARP reenvía las cabeceras al servicio, así que la correlación generada en el Gateway llega al microservicio.

1.4.3 Escribe el valor en la respuesta (con `OnStarting`, para que también funcione cuando la respuesta viene del servicio) y lo agrega a los logs del Gateway.

1.4.4 No se usa el `CorrelationMiddleware` de BuildingBlocks porque depende del contexto de correlación de la capa de aplicación, que el Gateway no registra.

## 1.5 Tenant

1.5.1 El Gateway no valida el tenant. Reenvía la cabecera `X-Tenant-Id` sin cambios, como cualquier otra cabecera, y cada servicio la valida con su `TenantMiddleware`.

1.5.2 En el Spec 1 el Gateway pasará a tomar el tenant del claim `tenant_id` del JWT, y descartará el `X-Tenant-Id` que envíe el cliente (diseño 1.6.6).
