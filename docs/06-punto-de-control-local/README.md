# 1. Grupo 6: punto de control de ejecución local

## 1.1 Objetivo

1.1.1 Levantar por primera vez la plataforma completa en la laptop con Docker Desktop (perfil `core`) y comprobar en ejecución el flujo de punta a punta: Gateway, servicio, SQL Server, outbox, RabbitMQ, consumidor, MongoDB, Redis y aislamiento entre tenants.

1.1.2 Es el primer grupo en el que los grupos 1 a 3 se ejecutan contra la infraestructura real. Hasta aquí solo compilaban.

## 1.2 Tareas realizadas

| Tarea | Descripción | Estado |
|---|---|---|
| 6.1 | Compilar con un único comando y levantar el perfil `core` | Completada |
| 6.2 | Verificar el flujo completo, el aislamiento entre tenants y el 400 sin tenant | Completada (9 de 9 pruebas OK, tras corregir un error) |
| 6.3 | Consultar al usuario ante dudas o fallos | Se encontró un fallo de código y se corrigió dentro del alcance del grupo. Se informa en 1.6 |

## 1.3 Línea de tiempo

```mermaid
flowchart LR
    A[deploy.ps1 core<br/>230 s] --> B[Prueba de humo 1<br/>6 OK, 3 FALLO]
    B --> C[Diagnóstico en logs<br/>Guid sin representación]
    C --> D[Corrección en<br/>BuildingBlocks]
    D --> E[Redespliegue<br/>solo sample]
    E --> F[Prueba de humo 2<br/>9 OK]
    F --> G[Verificación de<br/>cada almacén]
    G --> H[Reprocesar la<br/>cola de errores]
```

## 1.4 Arranque del perfil `core`

1.4.1 Comando: `powershell -ExecutionPolicy Bypass -File infra\scripts\deploy.ps1 core`.

1.4.2 Tardó 230 segundos, casi todo en la primera descarga de las imágenes de infraestructura (unos 1 MB/s). Las siguientes ejecuciones reutilizan las imágenes.

| Contenedor | Estado | Memoria usada / límite |
|---|---|---|
| `sqlserver` | healthy | 829 MB / 2048 MB |
| `rabbitmq` | healthy | 167 MB / 512 MB |
| `sample` | running | 122 MB / 256 MB |
| `mongo` | healthy | 121 MB / 512 MB |
| `observability` | running | 80 MB / 256 MB |
| `gateway` | running | 60 MB / 256 MB |
| `redis` | healthy | 5 MB / 256 MB |
| **Total** | | **unos 1,38 GB de 4,1 GB reservados** |

```mermaid
xychart-beta
    title "Memoria en uso frente al límite por contenedor (MB)"
    x-axis ["sqlserver", "rabbitmq", "sample", "mongo", "observ.", "gateway", "redis"]
    y-axis "MB" 0 --> 2100
    bar [2048, 512, 256, 512, 256, 256, 256]
    line [829, 167, 122, 121, 80, 60, 5]
```

1.4.3 Las barras son el límite y la línea es el uso real en reposo. Todos los contenedores usan menos de la mitad de su límite.

1.4.4 Las cuatro dependencias pasaron su health check en unos 11 segundos. MassTransit conectó con RabbitMQ 4.2 (`Bus started: rabbitmq://rabbitmq/`), y la migración `InitialCreate` se aplicó al arrancar.

## 1.5 Resultado de la prueba de humo

| N.º | Prueba | Ejecución 1 | Ejecución 2 (tras corregir) |
|---|---|---|---|
| P1 | Gateway `/health/live` | OK | OK |
| P2 | Sin tenant → 400 | OK | OK |
| P3 | Tenant inválido → 400 | OK | OK |
| P4 | Validación → 400 con `Name` y `Price` | OK | OK |
| P5 | `POST` → 201 con id | OK | OK |
| P6 | Se conserva `X-Correlation-Id` | OK | OK |
| P7 | El ítem aparece en el `GET` del tenant A | **FALLO** | OK, visible tras **0,6 s** |
| P8 | El tenant B no ve el ítem | **FALLO** (500) | OK |
| P9 | Nombre y precio correctos | **FALLO** | OK |

1.5.1 El detalle del script y de cada prueba está en [prueba de humo](prueba-de-humo.md).

## 1.6 Fallo encontrado y corrección

1.6.1 **Síntoma.** El `GET` devolvía 500 y el consumidor no actualizaba MongoDB. En los logs: `GuidSerializer cannot serialize a Guid when GuidRepresentation is Unspecified`.

1.6.2 **Causa.** El driver 3.x de MongoDB ya no tiene una representación de `Guid` por defecto, y hay que declararla. El repositorio filtra y guarda por `Id` y `TenantId`, que son `Guid`. El error no se detectó antes porque el grupo 2 solo compilaba.

1.6.3 **Corrección.** `MongoServiceCollectionExtensions.RegisterSerializers()` registra una sola vez, para todo el proceso, `GuidSerializer(GuidRepresentation.Standard)` (UUID, subtipo binario 4), también para `Guid?`. `AddMongo` lo llama. Todos los servicios futuros lo heredan.

1.6.4 **Segundo ajuste.** El middleware `ExceptionHandlerMiddleware` de ASP.NET registraba como `Error` cada respuesta 400 de validación, aunque `GlobalExceptionHandler` ya la gestionaba. Se fijó su nivel en `Fatal` en `appsettings.json` de `sample`. Los errores 500 los sigue registrando `GlobalExceptionHandler`.

1.6.5 Las dos correcciones se documentaron también en [02-building-blocks/infrastructure.md](../02-building-blocks/infrastructure.md).

## 1.7 Verificación en cada almacén

1.7.1 Detalle en [verificación de datos](verificacion-datos.md). Resumen:

| Almacén | Comprobación | Resultado |
|---|---|---|
| SQL Server | Filas por tenant | 2 filas, todas del tenant A |
| SQL Server | Mensajes pendientes en el outbox | 0: todos se publicaron |
| SQL Server | Migraciones aplicadas | `20261202002555_InitialCreate` |
| MongoDB | `TenantId` guardado como UUID estándar | Subtipo binario 4 |
| MongoDB | Precio como decimal exacto | `Decimal128` (25.90) |
| MongoDB | Índice por tenant | `TenantId_1` |
| Redis | Formato de claves | `sample:{tenant sin guiones}:items`, una clave por tenant. Desde el grupo 7 lleva versión: `...:items:v{n}` y `...:items:version` |
| RabbitMQ | Cola del consumidor | `sample-sample-item-created`, 1 consumidor |
| RabbitMQ | Cola de errores | `sample-sample-item-created_error` con 1 mensaje de la ejecución fallida |
| Observabilidad | Receptor OTLP | Escuchando en gRPC (18889) y HTTP (18890) |

## 1.8 Supuestos del diseño confirmados en ejecución

| Supuesto | Dónde estaba pendiente | Evidencia |
|---|---|---|
| Las cabeceras de tenant y correlación llegan al consumidor aunque el evento pase por el outbox | Grupo 3, 1.8.2.2 | El consumidor llegó a filtrar por `TenantId` (falló después, en MongoDB), y tras corregir actualizó el documento del tenant correcto |
| Outbox: ítem y evento en la misma transacción, publicación posterior | Grupo 3, 1.8.2.1 | 0 mensajes pendientes en `OutboxMessage` y el evento llegó al consumidor |
| Reintentos y cola de errores | Grupo 2, 1.7.2.2 | El evento con fallo terminó en la cola `_error` tras los reintentos |
| Aislamiento entre tenants en MongoDB y Redis | Grupo 2, 1.7.2.1 | P8, y una clave de caché por tenant |
| RabbitMQ 4.2 funciona con MassTransit 8.5 | Grupo 5, 1.5.1 | Bus iniciado, cola creada y mensajes entregados |
| El resolver DNS del Gateway usa la IP del contenedor | Grupo 4, 1.8.1 | El log del Gateway sondea `172.18.0.7:8080` |
| Nombre de la cola del consumidor | Grupo 3, 1.7.3 | `sample-sample-item-created` |

## 1.9 Qué NO se ha verificado

1.9.1 Que las trazas y métricas lleguen y se vean en el panel de observabilidad. El receptor OTLP escucha y `sample` no registró errores de exportación, pero no se abrió el panel para comprobarlo.

1.9.2 El aislamiento entre tenants en SQL Server con un tenant que intente leer o modificar datos de otro. P8 solo cubre la lectura en MongoDB. La prueba automática con ambos almacenes es la tarea 7.2.

1.9.3 El balanceo entre varias réplicas (perfil `full`). Es el grupo 10.

1.9.4 `deploy.sh` en Linux. Es el grupo 10.

## 1.10 Avisos aceptados

| Aviso en los logs | Motivo | Acción |
|---|---|---|
| Gateway: `Storing keys in a directory ... may not be persisted` y `No XML encryptor configured` | ASP.NET Data Protection guarda sus claves dentro del contenedor | Ninguna por ahora: el Gateway no emite cookies ni tokens protegidos. Revisar en el Spec 1 si se usan |
| Gateway: un sondeo fallido al arrancar | `sample` todavía no escuchaba | Ninguna: el siguiente sondeo fue correcto |
| Panel: `OTLP server is unsecured` | El receptor OTLP solo es accesible dentro de la red Docker | Ninguna en pruebas. En producción, clave de API |
| `sample`: `Falló CreateSampleItem` (Warning) | Es la prueba P4, que envía datos inválidos a propósito | Ninguna |

## 1.11 Estado en que queda el entorno

1.11.1 El perfil `core` sigue levantado en la laptop A, para revisarlo:

| Recurso | Dirección |
|---|---|
| API | `http://localhost:8080/api/sample/items` (con `X-Tenant-Id`) |
| Panel de RabbitMQ | `http://localhost:15672` (usuario `sales`, clave en `infra/.env`) |
| Panel de observabilidad | `http://localhost:18888` (token en `deploy.ps1 logs observability`) |

1.11.2 Para detenerlo: `powershell -ExecutionPolicy Bypass -File infra\scripts\deploy.ps1 down`. Los datos se conservan en los volúmenes.

## 1.12 Documentos de este grupo

1.12.1 [Prueba de humo](prueba-de-humo.md) y [Verificación de datos y reproceso de errores](verificacion-datos.md).
