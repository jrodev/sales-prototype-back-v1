# 1. API de `Sample`

## 1.1 Ubicación

1.1.1 `src/Services/Sample/Sales.Sample.Api/`. Proyecto web (`Microsoft.NET.Sdk.Web`).

## 1.2 Endpoints

| Método | Ruta | Cuerpo | Respuesta |
|---|---|---|---|
| `POST` | `/api/sample/items` | `{ "name": "...", "price": 10.5 }` | 201 con `{ "id": "..." }` |
| `GET` | `/api/sample/items` | | 200 con la lista de ítems del tenant |
| `GET` | `/health/live` | | Estado del proceso |
| `GET` | `/health/ready` | | Estado de SQL Server, MongoDB, Redis y RabbitMQ |

1.2.1 Todas las rutas `/api/...` exigen la cabecera `X-Tenant-Id` con un GUID. Sin ella responden 400.

1.2.2 Los endpoints solo traducen HTTP a comandos y consultas con `ISender` de MediatR. No contienen lógica.

## 1.3 Respuestas de error

| Caso | Código |
|---|---|
| Falta `X-Tenant-Id` o no es un GUID | 400 "Tenant no válido" |
| Nombre vacío, de más de 200 caracteres, o precio negativo | 400 con los errores por campo |
| Error inesperado | 500 sin detalles internos |

## 1.4 Consistencia eventual

1.4.1 `POST` escribe en SQL Server. El `GET` lee de MongoDB, que se actualiza cuando llega el evento. Un `GET` justo después de un `POST` puede no mostrar todavía el ítem nuevo.

1.4.2 Además, la lista se guarda en caché 5 minutos. El consumidor la invalida al procesar el evento, de modo que el retraso queda limitado al tiempo de entrega del mensaje.

## 1.5 Ejemplo de uso

1.5.1 Una vez que el entorno esté levantado (grupos 5 y 6):

```powershell
$tenant = "11111111-1111-1111-1111-111111111111"
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/sample/items `
  -Headers @{ "X-Tenant-Id" = $tenant } -ContentType "application/json" `
  -Body '{ "name": "Producto de prueba", "price": 25.90 }'

Invoke-RestMethod -Uri http://localhost:5000/api/sample/items -Headers @{ "X-Tenant-Id" = $tenant }
```

1.5.2 El puerto exacto se define en los grupos 4 y 5 (Gateway y Docker Compose).

## 1.6 `Program.cs`

1.6.1 Orden de arranque:
1. Observabilidad (Serilog y OpenTelemetry).
2. Manejo de errores, capa de aplicación, infraestructura y health checks.
3. Migraciones e índice de MongoDB (`SampleInfrastructureInitializer`).
4. Middlewares de errores, correlación y tenant.
5. Rutas de health checks y de la API.

1.6.2 Termina con `public partial class Program;`, que permite usar `WebApplicationFactory<Program>` en las pruebas del grupo 7.

## 1.7 Configuración

1.7.1 `appsettings.json` contiene solo valores no sensibles: niveles de log, `ApplyMigrationsOnStartup` (false), `Mongo:Database` (`salessample`) y `RabbitMq:Host` (`localhost`).

1.7.2 Las cadenas de conexión y las contraseñas NO están en el repositorio. Se pasan por variables de entorno, por ejemplo `ConnectionStrings__WriteConnection`, o por user-secrets en desarrollo local. Se definen en el `.env` del grupo 5.
