# 1. Pruebas de arquitectura

## 1.1 Propósito

1.1.1 Comprueban de forma automática el criterio 1.4.1.3: las dependencias entre capas van hacia el interior. Si alguien agrega, por ejemplo, una referencia a EF Core en la capa de aplicación, la prueba falla y el CI lo detecta.

1.1.2 Usan **NetArchTest.Rules** 1.3.2 (licencia MIT), que inspecciona los ensamblados compilados. No necesitan Docker y tardan menos de 2 segundos.

## 1.2 Reglas de los BuildingBlocks

1.2.1 Archivo: `tests/Sales.BuildingBlocks.Tests/Architecture/BuildingBlocksLayerTests.cs`.

| Prueba | Ensamblado | No puede depender de |
|---|---|---|
| `Domain_no_depende_de_otras_capas_ni_de_librerias_tecnicas` | `BuildingBlocks.Domain` | Application, Infrastructure, Web, MediatR, FluentValidation, EF Core, MongoDB, MassTransit, Redis, ASP.NET Core, Serilog, OpenTelemetry |
| `Application_no_depende_de_Infrastructure_ni_de_Web_ni_de_almacenes` | `BuildingBlocks.Application` | Infrastructure, Web, EF Core, MongoDB, MassTransit, Redis, ASP.NET Core, Serilog, OpenTelemetry |
| `Infrastructure_no_depende_de_Web` | `BuildingBlocks.Infrastructure` | Web, ASP.NET Core |
| `Web_no_depende_de_Infrastructure` | `BuildingBlocks.Web` | Infrastructure, EF Core, MassTransit |

## 1.3 Reglas del servicio `Sample`

1.3.1 Archivo: `tests/Sales.Sample.Tests/Architecture/SampleLayerTests.cs`. Cada servicio prueba sus propias capas, de modo que al copiar la plantilla también se copian sus pruebas.

| Prueba | Ensamblado | No puede depender de |
|---|---|---|
| `Domain_solo_depende_del_dominio_compartido` | `Sample.Domain` | Application, Infrastructure, Api y Contracts del servicio; Application, Infrastructure y Web compartidos; MediatR, FluentValidation y librerías técnicas |
| `Contracts_no_depende_de_ningun_otro_proyecto` | `Sample.Contracts` | Cualquier otro proyecto `Sales.*` y librerías técnicas |
| `Application_no_depende_de_Infrastructure_ni_de_la_Api_ni_de_almacenes` | `Sample.Application` | Infrastructure y Api del servicio; Infrastructure y Web compartidos; librerías técnicas |
| `Infrastructure_no_depende_de_la_Api` | `Sample.Infrastructure` | Api del servicio, Web compartido, ASP.NET Core |

```mermaid
flowchart TB
    Api[Sample.Api] --> Infra[Sample.Infrastructure]
    Api --> App[Sample.Application]
    Infra --> App
    App --> Dom[Sample.Domain]
    App --> Con[Sample.Contracts]
    Infra -. prohibido .-x Api
    App -. prohibido .-x Infra
    Dom -. prohibido .-x App
```

## 1.4 Cómo funciona

1.4.1 `Types.InAssembly(ensamblado).ShouldNot().HaveDependencyOnAny(espacios de nombres)` revisa todos los tipos del ensamblado. Si alguno usa un tipo de un espacio de nombres prohibido, la prueba falla y el mensaje lista los tipos que incumplen.

1.4.2 La comparación es por prefijo del espacio de nombres: `MongoDB` cubre `MongoDB.Driver`, `MongoDB.Bson`, etc.

## 1.5 Ubicación respecto al diseño

1.5.1 El diseño (1.4.5) ubicaba las pruebas de arquitectura en `Sales.BuildingBlocks.Tests`. Las de los BuildingBlocks están ahí. Las de `Sample` se pusieron en `Sales.Sample.Tests`, para que cada servicio sea dueño de sus reglas.
