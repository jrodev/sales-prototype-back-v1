# 1. Paquetes NuGet y licencias

## 1.1 Dónde se definen

1.1.1 Todas las versiones están en `Directory.Packages.props`, en la raíz. Los `.csproj` referencian los paquetes sin versión.

## 1.2 Versiones fijadas

| Paquete | Versión | Uso |
|---|---|---|
| MediatR | 12.5.0 | Mediador de CQRS |
| MassTransit, MassTransit.RabbitMQ, MassTransit.EntityFrameworkCore | 8.5.12 | Mensajería, outbox e inbox |
| FluentValidation y su extensión de DI | 12.2.0 | Validación de comandos |
| Microsoft.EntityFrameworkCore, .SqlServer, .Design | 9.0.23 | Acceso a SQL Server |
| MongoDB.Driver | 3.14.1 | Modelos de lectura |
| StackExchange.Redis | 2.13.23 | Caché |
| Microsoft.Extensions.Configuration.Binder, DependencyInjection.Abstractions, Logging.Abstractions | 9.0.23 | Base de configuración, DI y logging |
| Serilog.AspNetCore | 9.0.0 | Logs estructurados |
| Serilog.Formatting.Compact | 3.0.0 | Formato JSON de los logs |
| OpenTelemetry.\* (Extensions.Hosting, Exporter.OpenTelemetryProtocol, Instrumentation.AspNetCore, .Http, .Runtime) | 1.18.0 | Trazas y métricas |
| AspNetCore.HealthChecks.SqlServer, .MongoDb, .Redis | 9.0.0 | Health checks |

## 1.3 Licencias de MediatR y MassTransit

1.3.1 **MediatR.** La versión 12.5.0 es la última con licencia Apache-2.0. Desde la 13.0.0 (julio de 2025) la licencia es RPL-1.5 o una licencia comercial de Lucky Penny Software. Fuentes: [anuncio del autor en GitHub](https://github.com/LuckyPennySoftware/MediatR/discussions/1105) y [tabla de versiones y licencias](https://marketplace.visualstudio.com/items?itemName=ReadyStack.nuget-commercial-license-gate).

1.3.2 **MassTransit.** La versión 8 sigue siendo de código abierto y la 9 pasa a un modelo comercial. Fuente: [anuncio de MassTransit v9](https://masstransit.io/introduction/v9-announcement).

1.3.3 Mientras se use MediatR 12.5.0 y MassTransit 8.5.12, no hay costo de licencia. Las versiones 14 y 15 de MediatR y la 9.x de MassTransit aparecen publicadas en NuGet y no deben instalarse sin revisar su licencia.

1.3.4 Según un [análisis publicado por Milan Jovanović](https://milanjovanovic.tech/blog/mediatr-and-masstransit-going-commercial-what-this-means-for-you), los parches de seguridad de MassTransit v8 estaban previstos hasta 2026. No se verificó con la fuente oficial. Hay que revisar qué ocurre después, y valorar entonces una alternativa o la licencia comercial. Es un riesgo a decidir antes de ir a producción.

## 1.4 Licencias no verificadas en esta sesión

1.4.1 No se comprobó la licencia vigente de FluentValidation, MongoDB.Driver, StackExchange.Redis, Serilog, OpenTelemetry ni AspNetCore.HealthChecks. Históricamente son de código abierto, pero antes de producción conviene revisar el aviso de licencia de cada una.

## 1.5 Compatibilidad con .NET 9

1.5.1 **EF Core.** La línea 9.0.x corresponde a .NET 9. Existen versiones 10 y 11, pero son para otras versiones de la plataforma.

1.5.2 **OpenTelemetry.** Con OpenTelemetry 1.21.0, la restauración falló con el error NU1109: el paquete exige `Microsoft.Extensions.*` 11.0.0, y el proyecto usa 9.0.x. Se comprobó que las versiones 1.12.0 a 1.18.0 usan `Microsoft.Extensions.Hosting.Abstractions` 9.0.0 en el destino .NET 9, y se eligió 1.18.0. Las versiones 1.19 y 1.20 no se probaron.

1.5.3 **Serilog.AspNetCore.** Se eligió la 9.0.0, que corresponde a .NET 9.

1.5.4 **Regla.** Subir de versión un paquete exige revisar su licencia y su compatibilidad con .NET 9. La restauración con `CentralPackageTransitivePinningEnabled` falla ante cualquier conflicto, así que no pasará inadvertido.

## 1.6 Revisión de vulnerabilidades

1.6.1 Comando:

```powershell
dotnet list Sales.sln package --vulnerable --include-transitive
```

1.6.2 Resultado al terminar el grupo 2: ninguno de los cuatro proyectos tenía paquetes vulnerables.

1.6.3 Conviene repetirlo con cada cambio de paquetes y de forma periódica. El pipeline de CI (grupo 8) puede incorporarlo.
