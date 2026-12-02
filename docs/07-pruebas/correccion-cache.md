# 1. Corrección: caché versionada por tenant

## 1.1 Problema

1.1.1 Desde el grupo 3, el consumidor invalidaba la caché de la lista de ítems borrando sus claves por prefijo (`RemoveByPrefixAsync`, con `SCAN` en Redis). Esto deja abierta una condición de carrera:

```mermaid
sequenceDiagram
    participant G as Consulta (GET)
    participant M as MongoDB
    participant C as Consumidor
    participant R as Redis
    G->>R: busca sample:{t}:items → no está
    G->>M: lee la lista (sin el ítem nuevo)
    C->>M: upsert del ítem nuevo
    C->>R: borra sample:{t}:items
    G->>R: guarda la lista VIEJA (5 min)
    Note over G,R: Las consultas siguientes devuelven datos viejos durante 5 minutos
```

1.1.2 Además, `SCAN` recorre todo el espacio de claves de Redis, lo que se vuelve lento con mucho volumen.

1.1.3 Se encontró al diseñar las pruebas del grupo 7. Ninguna prueba lo había detectado, porque la ventana es de milisegundos. La corrección la aprobó el usuario.

## 1.2 Solución

1.2.1 Cada recurso de cada tenant tiene un **contador de versión** en Redis. La clave de los datos incluye la versión. Para invalidar ya no se borran claves: se incrementa el contador.

| Clave | Ejemplo | Expira |
|---|---|---|
| Versión | `sample:{tenant}:items:version` | No |
| Datos | `sample:{tenant}:items:v3` | Sí, a los 5 minutos |

```mermaid
sequenceDiagram
    participant G as Consulta (GET)
    participant M as MongoDB
    participant C as Consumidor
    participant R as Redis
    G->>R: GET version → 3
    G->>R: busca ...:items:v3 → no está
    G->>M: lee la lista (sin el ítem nuevo)
    C->>M: upsert del ítem nuevo
    C->>R: INCR version → 4
    G->>R: guarda la lista vieja en ...:items:v3
    Note over G,R: Nadie vuelve a leer v3: expira sola
    G->>R: (siguiente GET) version → 4, ...:items:v4 no está
    G->>M: lee la lista con el ítem nuevo
```

1.2.2 **Por qué es correcta en cualquier orden.** El consumidor actualiza MongoDB **antes** de incrementar la versión. Hay dos casos posibles:
- 1.2.2.1 La consulta lee la versión antes del incremento. Entonces guarda en la versión vieja, que deja de leerse.
- 1.2.2.2 La consulta lee la versión después del incremento. Entonces también lee MongoDB después del upsert, y sus datos ya incluyen el cambio.

1.2.3 `INCR` es atómico en Redis: dos eventos simultáneos producen dos versiones distintas.

## 1.3 Cambios en el código

| Archivo | Cambio |
|---|---|
| `BuildingBlocks.Application/Caching/ICacheService.cs` | Se quitan `RemoveByPrefixAsync` y `CacheKeys.PrefixFor`. Se agregan `GetVersionAsync`, `IncrementVersionAsync`, `CacheKeys.VersionKey`, `CacheKeys.Versioned` y la extensión `GetOrCreateVersionedAsync` |
| `BuildingBlocks.Infrastructure/Caching/RedisCacheService.cs` | Versión con `GET` e `INCR`. Se elimina el `SCAN` |
| `Sample.Application/Items/GetSampleItems.cs` | Usa `GetOrCreateVersionedAsync` |
| `Sample.Infrastructure/Messaging/SampleItemCreatedConsumer.cs` | Tras el upsert, `IncrementVersionAsync` en lugar de `RemoveByPrefixAsync` |
| `infra/docker-compose.yml` | Redis pasa de `allkeys-lru` a `volatile-lru` (ver 1.4) |

1.3.1 Uso en un servicio nuevo:

```csharp
// Consulta
return await cache.GetOrCreateVersionedAsync("catalog", tenant.TenantId, "products",
    ct => LoadProductsAsync(ct), TimeSpan.FromMinutes(5), cancellationToken: ct);

// Consumidor: primero el modelo de lectura, después la versión
await repository.UpsertAsync(document, ct);
await cache.IncrementVersionAsync(CacheKeys.VersionKey("catalog", tenant.TenantId, "products"), ct);
```

## 1.4 Política de memoria de Redis

1.4.1 Los contadores de versión no expiran. Con `allkeys-lru`, Redis podría expulsar un contador al llenarse la memoria. El contador volvería a 0 y podría reactivar una clave `v0` o `v1` vieja que aún no hubiera expirado.

1.4.2 Con `volatile-lru`, Redis solo expulsa claves con expiración, es decir, los datos en caché, y nunca los contadores. Los contadores ocupan pocos bytes (uno por recurso y tenant).

## 1.5 Prueba de regresión

1.5.1 `tests/Sales.Sample.Tests/Caching/CacheInvalidationRaceTests.cs` (categoría `Unit`, sin Docker) reproduce la carrera de forma determinista. Usa una caché en memoria y un repositorio que, entre la lectura y la devolución, ejecuta lo mismo que el consumidor: upsert e incremento de versión.

| Prueba | Comprueba |
|---|---|
| `Una_invalidacion_durante_la_consulta_no_deja_datos_viejos_en_cache` | La segunda consulta devuelve el ítem nuevo. Con el borrado por prefijo, devolvía la lista vieja guardada en caché |
| `Sin_eventos_la_segunda_consulta_sale_de_la_cache` | Sin eventos, la segunda consulta no vuelve a leer MongoDB |
| `Las_claves_incluyen_tenant_y_version` | Formato de las claves |

1.5.2 La justifica el criterio 1.4.5.4 (invalidar las claves afectadas cuando un evento modifica los datos).

## 1.6 Verificación

| Verificación | Resultado |
|---|---|
| Compilación | 0 errores, 0 advertencias |
| Pruebas automáticas | 25 de 25 OK (las 22 anteriores y las 3 de regresión) |
| Redespliegue del perfil `core` | Se recrearon `redis`, `sample` y `gateway` |
| Prueba de humo | 9 de 9 OK; el ítem nuevo visible tras 0,7 s |
| Política de Redis | `volatile-lru` |

1.6.1 Claves de Redis después de la prueba de humo:

```text
sample:11111111111111111111111111111111:items:version   = 1
sample:11111111111111111111111111111111:items:v1        (lista actual, con el ítem nuevo)
sample:11111111111111111111111111111111:items:v0        (lista anterior al evento: nadie la lee, expira)
sample:22222222222222222222222222222222:items:v0        (tenant B, sin eventos: versión 0)
```

1.6.2 La clave `v0` del tenant A es justo el caso de la carrera. La prueba de humo consultó (P7) antes de que llegara el evento y guardó la lista vieja. El consumidor subió la versión a 1, y la consulta siguiente leyó `v1`. Con el mecanismo anterior, esa lista vieja podía haberse guardado después del borrado y quedarse 5 minutos.
