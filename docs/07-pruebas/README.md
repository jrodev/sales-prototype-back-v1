# 1. Grupo 7: pruebas automáticas exigidas por los requisitos

## 1.1 Objetivo

1.1.1 Convertir en pruebas automáticas, repetibles y aptas para el CI, las comprobaciones que exigen tres criterios del Spec 0:

| Criterio | Exigencia | Pruebas |
|---|---|---|
| 1.4.1.3 | Las dependencias entre capas van hacia el interior | 8 pruebas de arquitectura |
| 1.4.7.6 | Un tenant no puede leer datos de otro | 11 pruebas de aislamiento (SQL Server y MongoDB) |
| 1.4.3.6 | El flujo comando, evento, modelo de lectura y consulta funciona | 3 pruebas del flujo con la API real |
| 1.4.5.4 | Al llegar un evento se invalida la caché afectada | 3 pruebas de regresión de la caché (agregadas con la corrección de 1.8) |

1.1.2 Son las únicas pruebas automáticas del Spec 0, porque el steering (1.1.4) solo admite las que exigen los requisitos. Las 3 de regresión de la caché las justifica el criterio 1.4.5.4.

## 1.2 Tareas realizadas

| Tarea | Descripción | Estado |
|---|---|---|
| 7.1 | Pruebas de arquitectura con NetArchTest | Completada: 8 de 8 OK (4 de BuildingBlocks y 4 de `Sample`) |
| 7.2 | Aislamiento de tenant en SQL Server y MongoDB con Testcontainers | Completada: 11 de 11 OK |
| 7.3 | Flujo comando, evento, modelo de lectura y consulta con Testcontainers | Completada: 3 de 3 OK |

## 1.3 Proyectos de prueba

| Proyecto | Contenido | ¿Necesita Docker? |
|---|---|---|
| `tests/Sales.BuildingBlocks.Tests` | Arquitectura de los BuildingBlocks (4 pruebas) | No |
| `tests/Sales.Sample.Tests` | Arquitectura de `Sample` (4), regresión de caché (3), aislamiento (11) y flujo CQRS (3) | Sí, para las 14 de integración |
| `tests/Directory.Build.props` | Paquetes comunes de prueba (xUnit, Test SDK) | |

1.3.1 Las pruebas llevan la categoría `Architecture`, `Unit` o `Integration`, para poder ejecutarlas por separado.

## 1.4 Cómo ejecutarlas

```powershell
# Todas (requiere Docker Desktop en marcha)
dotnet test Sales.sln

# Solo las que no necesitan Docker
dotnet test Sales.sln --filter "Category=Architecture|Category=Unit"

# Solo las de integración
dotnet test Sales.sln --filter "Category=Integration"
```

1.4.1 No hace falta tener levantado el perfil `core`: Testcontainers crea y elimina sus propios contenedores, en puertos aleatorios, sin tocar los del perfil.

## 1.5 Resultados

```mermaid
pie showData title 25 pruebas por tipo (todas OK)
    "Arquitectura" : 8
    "Aislamiento de tenant" : 11
    "Flujo CQRS" : 3
    "Regresión de caché" : 3
```

| Ejecución | Resultado | Duración |
|---|---|---|
| 1 | 21 de 22: falló la prueba principal del flujo CQRS (ver 1.6) | 62 s, incluida la primera descarga de `ryuk` |
| 2 (tras corregir) | 22 de 22 OK | 24 s |
| 3 (estabilidad) | 22 de 22 OK | 18 s (14 s las de `Sample`) |
| 4 (estabilidad) | 22 de 22 OK | 18 s (14 s las de `Sample`) |
| 5 (con la corrección de la caché) | 25 de 25 OK | 23 s |

1.5.2 Las pruebas de arquitectura tardan menos de 0,1 s. Casi todo el tiempo de las de integración es el arranque de los cuatro contenedores, que ocurre una sola vez por ejecución.

1.5.1 El detalle de cada prueba está en [pruebas de arquitectura](pruebas-de-arquitectura.md) y [pruebas de integración](pruebas-de-integracion.md).

## 1.6 Problemas encontrados y cómo se resolvieron

| Problema | Causa | Solución |
|---|---|---|
| Error CS0618 al compilar | En Testcontainers 4.17 el constructor sin parámetros de los builders está obsoleto, y las advertencias son errores | Se pasa la imagen en el constructor: `new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")` |
| El ítem del flujo CQRS no llegaba al modelo de lectura | xUnit crea una instancia de la clase por prueba, y cada una levantaba su propia API con su propio bus de MassTransit. Una API se descartó antes de que su bus terminara de arrancar, y su consumidor quedó conectado. RabbitMQ le entregó el evento y falló con `ObjectDisposedException` | La API se levanta una sola vez para toda la colección, en `SampleInfrastructureFixture.GetApiClientAsync()` |
| RabbitMQ en puerto aleatorio | `AddMessaging` solo admitía el 5672 | Nueva opción `RabbitMq:Port` en los BuildingBlocks (por defecto 5672) |
| Las pruebas en segundo plano tardaban en empezar | Los comandos en segundo plano de la terminal se ejecutan en cola | Se ejecutaron en primer plano |

1.6.1 La lección del segundo problema también aplica en producción: varias instancias de un servicio pueden consumir la misma cola, y RabbitMQ reparte los mensajes entre ellas. Es lo esperado con réplicas (grupo 10), siempre que todas las instancias estén sanas.

## 1.7 Paquetes agregados

| Paquete | Versión | Licencia | Uso |
|---|---|---|---|
| `Microsoft.NET.Test.Sdk` | 18.12.0 | MIT | Ejecución de pruebas |
| `xunit` | 2.9.3 | Apache-2.0 | Framework de pruebas |
| `xunit.runner.visualstudio` | 4.0.1 | Apache-2.0 | Runner (soporta xUnit v2) |
| `NetArchTest.Rules` | 1.3.2 | MIT (verificado en el repositorio, el paquete no la declara) | Pruebas de arquitectura |
| `Testcontainers.MsSql`, `.MongoDb`, `.RabbitMq`, `.Redis` | 4.17.0 | MIT | Contenedores efímeros |
| `Microsoft.AspNetCore.Mvc.Testing` | 9.0.23 | MIT | API en memoria |

1.7.1 No se usa **FluentAssertions**: desde la versión 8 su licencia es de uso no comercial. Se usan las aserciones de xUnit.

1.7.2 Ninguno arrastra paquetes `Microsoft.Extensions` 10 u 11: Testcontainers pide `Logging.Abstractions` 8.0.3 o superior y Mvc.Testing está en la línea 9.0.23.

## 1.8 Riesgo encontrado al diseñar las pruebas: caché obsoleta (corregido)

1.8.1 Al revisar el flujo para escribir las pruebas se identificó una condición de carrera en la consulta con caché, que existe desde el grupo 3. No la detectó ninguna prueba, porque la ventana es de milisegundos:

```mermaid
sequenceDiagram
    participant G as GET (consulta)
    participant M as MongoDB
    participant C as Consumidor
    participant R as Redis
    G->>R: busca la clave: no está
    G->>M: lee la lista (sin el ítem nuevo)
    C->>M: upsert del ítem nuevo
    C->>R: borra la clave del tenant
    G->>R: guarda la lista vieja (5 minutos)
```

1.8.2 Si el consumidor actualiza MongoDB e invalida la caché justo entre la lectura y la escritura en caché de una consulta, la lista vieja queda guardada hasta 5 minutos.

1.8.3 **Corregido** con aprobación del usuario: la caché usa una versión por recurso y tenant. El consumidor incrementa un contador en Redis en lugar de borrar claves, y la consulta incluye esa versión en la clave. Una escritura tardía queda en una versión vieja que nadie vuelve a leer, y se elimina el `SCAN` de Redis. Detalle, diagramas y verificación en [corrección de la caché](correccion-cache.md).

## 1.9 Qué NO cubren estas pruebas

1.9.1 El Gateway. Se probó en ejecución en los grupos 4 y 6, pero no tiene pruebas automáticas, porque ningún criterio las exige.

1.9.2 El balanceo entre réplicas y el despliegue en la VM (grupo 10).

1.9.3 La exportación de trazas al panel de observabilidad.

## 1.10 Documentos de este grupo

1.10.1 [Pruebas de arquitectura](pruebas-de-arquitectura.md), [Pruebas de integración](pruebas-de-integracion.md) y [Corrección de la caché](correccion-cache.md).
