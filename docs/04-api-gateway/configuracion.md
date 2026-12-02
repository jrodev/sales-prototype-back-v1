# 1. Configuración del Gateway

## 1.1 Archivos

| Archivo | Uso |
|---|---|
| `appsettings.json` | Configuración base, pensada para Docker: destino `http://sample:8080` y resolver DNS activado |
| `appsettings.Development.json` | Desarrollo local sin Docker: destino `http://localhost:5101` y resolver DNS desactivado |
| `Properties/launchSettings.json` | Puerto local del Gateway: `http://localhost:5000` |

1.1.1 El servicio `Sample` también tiene ahora `Properties/launchSettings.json`, con el puerto local `http://localhost:5101`.

## 1.2 Ruta

```json
"Routes": {
  "sample": {
    "ClusterId": "sample",
    "Match": { "Path": "/api/sample/{**catch-all}" }
  }
}
```

1.2.1 Todo lo que empieza por `/api/sample/` se envía al clúster `sample`. La ruta y la consulta llegan sin cambios al servicio (por ejemplo, `/api/sample/items?x=1`).

1.2.2 Una ruta que no coincide con ninguna regla devuelve 404 desde el Gateway.

## 1.3 Clúster

| Opción | Valor | Efecto |
|---|---|---|
| `LoadBalancingPolicy` | `RoundRobin` | Reparte las peticiones en turno entre los destinos sanos |
| `HealthCheck.AvailableDestinationsPolicy` | `HealthyAndUnknown` | Solo usa destinos sanos o aún sin sondear. Si no queda ninguno, responde 503. Se cambió desde el valor por defecto `HealthyOrPanic` (ver [README](README.md), 1.7.1) |
| `HealthCheck.Active.Path` | `/health/ready` | Sondea cada destino en esa ruta |
| `HealthCheck.Active.Interval` | 10 s | Frecuencia del sondeo |
| `HealthCheck.Active.Timeout` | 5 s | Tiempo máximo de cada sondeo |
| `HealthCheck.Active.Policy` | `ConsecutiveFailures` | Marca el destino como no sano tras varios fallos seguidos |
| `ConsecutiveFailuresHealthPolicy.Threshold` | 2 | Número de fallos seguidos (en `Metadata`) |
| `HealthCheck.Passive.Policy` | `TransportFailureRate` | Además retira un destino si fallan las conexiones de las peticiones reales |
| `HealthCheck.Passive.ReactivationPeriod` | 30 s | Tiempo antes de volver a probar un destino retirado de forma pasiva |
| `HttpRequest.ActivityTimeout` | 30 s | Tiempo máximo sin actividad en una petición reenviada |

1.3.1 Con la configuración actual, un destino caído se retira del reparto en unos 20 segundos (2 sondeos de 10 s). Cuando vuelve a responder, el siguiente sondeo correcto lo reincorpora.

## 1.4 Resolver DNS

1.4.1 En Docker Compose, varias réplicas de un servicio comparten un nombre (por ejemplo, `sample`) y el DNS interno de Docker devuelve una IP por réplica.

1.4.2 Sin ayuda, YARP vería un solo destino (`http://sample:8080`), y el reparto quedaría en manos de la conexión HTTP, que tiende a reutilizar la misma IP. Además, un solo destino no permite retirar una réplica concreta.

1.4.3 Por eso se activa `AddDnsDestinationResolver` de YARP. Convierte cada nombre de host en un destino por IP, de modo que RoundRobin y los health checks actúan por instancia. Ver la [documentación oficial de destination resolvers](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/destination-resolvers?view=aspnetcore-9.0).

| Opción (`Gateway:`) | Valor | Efecto |
|---|---|---|
| `UseDnsDestinationResolver` | `true` (Docker) o `false` (local) | Activa el resolver |
| `DnsRefreshSeconds` | 30 | Cada cuánto se vuelve a resolver el nombre. Se bajó de los 5 minutos por defecto para detectar antes las réplicas nuevas |

1.4.4 El resolver se limita a IPv4 (`AddressFamily.InterNetwork`), que es lo que usa la red de Docker por defecto.

## 1.5 Cómo agregar un servicio nuevo

1.5.1 Agregar una ruta y un clúster en `appsettings.json`, copiando los de `sample` y cambiando el prefijo de la ruta y la dirección del destino.

1.5.2 Agregar el destino local en `appsettings.Development.json`, con un puerto libre.

1.5.3 Todos los servicios deben exponer `/health/ready`, porque el clúster lo sondea.

## 1.6 Configuración por variables de entorno

1.6.1 Cualquier valor se puede sustituir con variables de entorno, usando `__` como separador. Por ejemplo:

```text
ReverseProxy__Clusters__sample__Destinations__sample__Address=http://sample:8080
Gateway__UseDnsDestinationResolver=true
```

1.6.2 Esto se usará en el `docker-compose.yml` del grupo 5.
