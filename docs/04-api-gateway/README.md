# 1. Grupo 4: API Gateway con YARP

## 1.1 Objetivo

1.1.1 Crear el punto único de entrada HTTP de la plataforma. El Gateway enruta cada petición al microservicio que corresponde, reparte la carga entre sus instancias, retira las que fallan y garantiza el identificador de correlación.

1.1.2 Cumple el requisito 1.4.2 del Spec 0 (criterios 1.4.2.1 a 1.4.2.4).

## 1.2 Tareas realizadas

| Tarea | Descripción | Estado |
|---|---|---|
| 4.1 | `Sales.Gateway` con YARP, la ruta `/api/sample/**` y el clúster `sample` con RoundRobin | Completada |
| 4.2 | Health checks activos hacia `/health/ready` de cada instancia | Completada |
| 4.3 | Generar y propagar `X-Correlation-Id`, y reenviar `X-Tenant-Id` | Completada |

## 1.3 Arquitectura

```mermaid
flowchart LR
    C[Cliente] -->|:5000| G[Sales.Gateway]
    G -->|/api/sample/**| D{Resolver DNS}
    D --> S1[Sample instancia 1]
    D --> S2[Sample instancia 2]
    G -. sondeo /health/ready cada 10 s .-> S1
    G -. sondeo /health/ready cada 10 s .-> S2
```

1.3.1 El detalle está en [código](codigo.md) y [configuración](configuracion.md).

## 1.4 Paquete nuevo

1.4.1 `Yarp.ReverseProxy` 2.3.0, licencia MIT. Su destino `net8.0` funciona en .NET 9 y solo depende de `System.IO.Hashing` 8.0.0, de modo que no arrastra paquetes `Microsoft.Extensions` 11 (el problema que tuvo OpenTelemetry en el grupo 2). Se agregó a `Directory.Packages.props`.

## 1.5 Puertos locales

| Aplicación | Puerto local (sin Docker) | Puerto en contenedor (grupo 5) |
|---|---|---|
| `Sales.Gateway` | 5000 | 8080, publicado hacia el host |
| `Sales.Sample.Api` | 5101 | 8080, solo en la red interna de Docker |

## 1.6 Verificación realizada en ejecución

1.6.1 A diferencia de los grupos anteriores, el Gateway sí se probó en ejecución, porque no necesita bases de datos. Como el servicio `Sample` no puede arrancar sin SQL Server, MongoDB, Redis y RabbitMQ, en su lugar se usó un servidor de eco en el puerto 5101 que devuelve la ruta y las cabeceras que recibe.

1.6.2 Resultados:

| N.º | Prueba | Resultado esperado | Resultado obtenido |
|---|---|---|---|
| T1 | `GET /health/live` del Gateway | 200 | 200 `Healthy` |
| T2 | `GET /api/sample/items?x=1` con tenant y sin correlación | El servicio recibe la ruta con la consulta, el tenant y una correlación generada; la respuesta trae la misma correlación | 200. El eco recibió `/api/sample/items?x=1`, el tenant `1111…` y la correlación `50384728…`, que también volvió en la respuesta |
| T3 | Igual, con `X-Correlation-Id: prueba-123` | La correlación del cliente se conserva | 200. El eco recibió `prueba-123` y la respuesta trajo `prueba-123` |
| T4 | `GET /api/otra` | 404 | 404 |
| T5 | Destino detenido, política por defecto | Retirar el destino | El Gateway lo marcó `Unhealthy` tras 2 sondeos fallidos, pero respondió 502 (ver 1.7.1) |
| T6 | `GET /health/live` con el destino caído | El Gateway sigue sano | 200 `Healthy` |
| T7 | Destino detenido, política `HealthyAndUnknown` | 503 | 503. El log registró `NoAvailableDestinations` tras marcar el destino `Unhealthy` con 2 sondeos fallidos (10:50:53 y 10:51:07) |
| T8 | Destino vuelve a responder | 200 tras el siguiente sondeo | 200 con el cuerpo del eco |

1.6.3 En los logs del Gateway se comprobó también que cada línea de una petición incluye `CorrelationId` y `Service = gateway`.

1.6.4 La solución completa (10 proyectos) compila con 0 errores y 0 advertencias.

## 1.7 Problemas encontrados y cómo se resolvieron

1.7.1 **Tráfico a destinos caídos.** La política de destinos disponibles por defecto de YARP es `HealthyOrPanic`: si ningún destino está sano, vuelve a usarlos todos ("modo pánico"). Con el único destino caído, el Gateway seguía intentando y devolvía 502. Esto no cumple el criterio 1.4.2.3. Se configuró `AvailableDestinationsPolicy: HealthyAndUnknown`, con la que el Gateway responde 503 cuando no queda ningún destino sano. Fuente: [documentación de health checks de YARP](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/dests-health-checks?view=aspnetcore-9.0).

1.7.2 **Consecuencia de esa decisión.** `/health/ready` comprueba SQL Server, MongoDB, Redis y RabbitMQ. Si una de esas dependencias cae, todas las réplicas quedan no sanas y el Gateway devuelve 503 para todo el servicio, aunque parte de él pudiera funcionar. Es el comportamiento que pide el requisito, pero hay que tenerlo presente. Si en el futuro se prefiere disponibilidad parcial, la alternativa es sondear una ruta más ligera o volver a `HealthyOrPanic`.

1.7.3 **Servidor de prueba que no se detenía.** Al cerrar la terminal en segundo plano, el servidor de eco siguió vivo en su proceso de PowerShell (el Gateway no registró más fallos de sondeo). Se identificó el proceso con `netsh http show servicestate` (PID 26192) y se detuvo. En la segunda ronda se usó `Start-Job`, que se detiene de forma fiable con `Stop-Job`.

## 1.8 Qué NO se ha verificado

1.8.1 El reparto RoundRobin entre varias instancias y el resolver DNS. Requieren varias réplicas en Docker y se comprueban en el grupo 10 con el perfil `full`.

1.8.2 El enrutamiento hacia el servicio `Sample` real. Se comprueba en el grupo 6.

1.8.3 La exportación de trazas del Gateway al panel de observabilidad. Se comprueba cuando exista el panel (grupo 5).

## 1.9 Cómo ejecutarlo en local

```powershell
dotnet run --project src/Gateway/Sales.Gateway --launch-profile http
```

1.9.1 Con `ASPNETCORE_ENVIRONMENT=Development` (lo fija el perfil `http`), el Gateway envía `/api/sample/**` a `http://localhost:5101`.

## 1.10 Documentos de este grupo

1.10.1 [Código](codigo.md) y [Configuración](configuracion.md).
