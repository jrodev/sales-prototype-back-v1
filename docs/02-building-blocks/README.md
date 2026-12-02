# 1. Grupo 2: componentes compartidos (BuildingBlocks)

## 1.1 Objetivo

1.1.1 Crear las librerías técnicas que todos los microservicios reutilizan: base de dominio, piezas de CQRS, acceso a SQL Server, MongoDB, Redis y RabbitMQ, y lo común de las APIs. Se evita así repetir en cada servicio el multi-tenancy, la caché, la mensajería, el manejo de errores y la observabilidad.

1.1.2 Cumple, en la parte de código, los requisitos 1.4.3, 1.4.5, 1.4.6, 1.4.7 y 1.4.8 del Spec 0, y sienta la base de los requisitos 1.4.1 y 1.4.4.

## 1.2 Tareas realizadas

| Tarea | Descripción | Estado |
|---|---|---|
| 2.1 | `Sales.BuildingBlocks.Domain` | Completada |
| 2.2 | `Sales.BuildingBlocks.Application` | Completada |
| 2.3.1 | `TenantDbContext` con filtros globales | Completada |
| 2.3.2 | `RedisCacheService` | Completada |
| 2.3.3 | Repositorio base de MongoDB | Completada |
| 2.3.4 | Extensión de MassTransit | Completada |
| 2.4.1 | Middleware de correlación y de tenant | Completada |
| 2.4.2 | Manejador global de errores | Completada |
| 2.4.3 | Serilog, OpenTelemetry y health checks | Completada |

## 1.3 Los cuatro proyectos

| Proyecto | Responsabilidad | Documento |
|---|---|---|
| `Sales.BuildingBlocks.Domain` | Clases base del dominio y marca de entidades por tenant | [domain.md](domain.md) |
| `Sales.BuildingBlocks.Application` | CQRS, validación, contexto de tenant, caché y registro de dependencias | [application.md](application.md) |
| `Sales.BuildingBlocks.Infrastructure` | EF Core, Redis, MongoDB y MassTransit | [infrastructure.md](infrastructure.md) |
| `Sales.BuildingBlocks.Web` | Middlewares, errores, logs, trazas y health checks | [web.md](web.md) |

1.3.1 Ubicación: `src/BuildingBlocks/<nombre del proyecto>/`.

## 1.4 Dependencias entre proyectos

```mermaid
flowchart LR
    Web[BuildingBlocks.Web] --> App[BuildingBlocks.Application]
    Infra[BuildingBlocks.Infrastructure] --> App
    App --> Dom[BuildingBlocks.Domain]
```

1.4.1 Las dependencias van hacia el interior. `Domain` no depende de nada. Esto se verificará con una prueba de arquitectura en el grupo 7.

1.4.2 `Web` no depende de `Infrastructure`: recibe las cadenas de conexión por configuración y no usa las clases de acceso a datos.

## 1.5 Cómo se conectan en un microservicio

1.5.1 Lo siguiente es el uso previsto. Se implementa en el grupo 3 con el servicio `Sample`; no existe todavía.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.AddSalesObservability("sample");            // Serilog + OpenTelemetry
builder.Services.AddWebBuildingBlocks();            // errores ProblemDetails
builder.Services.AddApplicationBuildingBlocks(      // MediatR, validación, tenant
    typeof(SampleApplicationMarker).Assembly);
builder.Services.AddRedisCache(builder.Configuration);
builder.Services.AddMongo(builder.Configuration);
builder.Services.AddMessaging<SampleDbContext>(     // RabbitMQ + outbox/inbox
    builder.Configuration, "sample", typeof(SampleInfrastructureMarker).Assembly);
builder.Services.AddSalesHealthChecks(builder.Configuration);

var app = builder.Build();
app.UseWebBuildingBlocks();                         // errores, correlación, tenant
app.MapSalesHealthChecks();
app.Run();
```

## 1.6 Verificación realizada

1.6.1 Compilación de toda la solución: 0 errores y 0 advertencias (las advertencias son errores por `TreatWarningsAsErrors`).

1.6.2 Análisis de vulnerabilidades (`dotnet list package --vulnerable --include-transitive`): sin paquetes vulnerables en los cuatro proyectos.

## 1.7 Qué NO se ha verificado

1.7.1 Ninguna clase se ha ejecutado contra SQL Server, MongoDB, Redis o RabbitMQ. Que compile no demuestra que funcione.

1.7.1.1 **Actualización del grupo 6:** se comprobaron en ejecución los puntos 1.7.2.2 a 1.7.2.5 y el aislamiento de lectura en MongoDB y Redis. Falta la prueba automática de aislamiento en SQL Server (tarea 7.2). Ver [06-punto-de-control-local](../06-punto-de-control-local/README.md), 1.8.

1.7.2 Puntos que dependen de la ejecución real y que se comprueban en los grupos 6 y 7:
- 1.7.2.1 Que el filtro de tenant de `TenantDbContext` aísle los datos entre empresas.
- 1.7.2.2 Que el outbox publique los eventos y que el inbox ignore los duplicados.
- 1.7.2.3 Que las cabeceras de tenant y correlación lleguen de la petición HTTP hasta el consumidor del evento.
- 1.7.2.4 Que `RemoveByPrefixAsync` invalide las claves esperadas en Redis. (Reemplazado en el grupo 7 por la invalidación con versión.)
- 1.7.2.5 Que `/health/ready` refleje el estado de las cuatro dependencias.

## 1.8 Problemas encontrados y cómo se resolvieron

| Problema | Causa | Solución |
|---|---|---|
| Error NU1109 al restaurar `Sales.BuildingBlocks.Web` | OpenTelemetry 1.21.0 exige paquetes `Microsoft.Extensions.*` 11.0.0, y el proyecto usa 9.0.x | Se fijó OpenTelemetry en 1.18.0, cuyo destino .NET 9 usa `Microsoft.Extensions` 9.0.0 |
| Los scripts `.ps1` no se pueden ejecutar | La política de ejecución de PowerShell los bloquea en esta laptop | Se ejecutaron los comandos directamente, sin scripts |
| La terminal tarda en devolver la salida | Comportamiento del entorno | Los resultados largos se escribieron en un archivo temporal, que se leyó y se borró |

## 1.9 Documentos de este grupo

1.9.1 [Domain](domain.md), [Application](application.md), [Infrastructure](infrastructure.md), [Web](web.md) y [Paquetes y licencias](paquetes-y-licencias.md).
