# 1. Pruebas de integración con Testcontainers

## 1.1 Propósito

1.1.1 Comprueban contra SQL Server, MongoDB, RabbitMQ y Redis reales lo que el grupo 6 verificó a mano, de forma repetible y automática para el CI:
- 1.1.1.1 El aislamiento entre tenants (criterio 1.4.7.6).
- 1.1.1.2 El flujo CQRS completo (criterio 1.4.3.6).

1.1.2 Usan **Testcontainers** 4.17.0 (licencia MIT). Cada ejecución crea contenedores nuevos en puertos aleatorios y los elimina al terminar, sin tocar los contenedores del perfil `core`.

## 1.2 Infraestructura compartida

1.2.1 `SampleInfrastructureFixture` levanta los cuatro contenedores en paralelo, una sola vez para todas las pruebas de la colección `Integracion`:

| Contenedor | Imagen | Configuración |
|---|---|---|
| SQL Server | `mcr.microsoft.com/mssql/server:2022-latest` | Contraseña generada por Testcontainers |
| MongoDB | `mongo:8.0` | Usuario y contraseña de Testcontainers |
| RabbitMQ | `rabbitmq:4.2-management` | Usuario `sales` (el usuario `guest` solo puede conectarse desde dentro del contenedor) |
| Redis | `redis:7.4-alpine` | Sin contraseña |

1.2.2 Se usan las mismas imágenes que `infra/.env`, de modo que no hay descargas adicionales en la laptop. Testcontainers además descarga una vez su contenedor auxiliar `testcontainers/ryuk`, que elimina los contenedores huérfanos si una ejecución se interrumpe.

1.2.3 Las pruebas de la colección se ejecutan en serie (xUnit no paraleliza dentro de una colección). Cada prueba usa tenants nuevos (`Guid.NewGuid()`) y bases de datos propias de cada clase, así que no dependen del orden ni de datos previos.

```mermaid
flowchart LR
    subgraph fixture[SampleInfrastructureFixture]
        SQL[(SQL Server)]
        MG[(MongoDB)]
        MQ{{RabbitMQ}}
        RD[(Redis)]
    end
    TI[TenantIsolationTests] --> SQL
    TI --> MG
    CF[CqrsFlowTests] --> API[Sample.Api en memoria<br/>WebApplicationFactory]
    API --> SQL
    API --> MG
    API --> MQ
    API --> RD
```

## 1.3 Aislamiento entre tenants (`TenantIsolationTests`)

1.3.1 Usan directamente `SampleDbContext`, `SampleReadDbContext` y `SampleItemReadRepository`, cada uno con un `TenantContext` fijado al tenant de la prueba. Base de datos SQL `SalesSampleIsolation` y base Mongo `salessample_isolation`.

| Prueba | Qué intenta | Resultado esperado |
|---|---|---|
| `Sql_un_tenant_no_ve_los_registros_de_otro` | B consulta los ítems de A | No los ve; A sí |
| `Sql_el_contexto_de_lectura_tambien_filtra_por_tenant` | B lee por el contexto de la réplica | No los ve |
| `Sql_un_tenant_no_puede_modificar_un_registro_de_otro` | B carga el ítem de A saltándose el filtro y lo modifica | `SaveChanges` lanza un error; el ítem no cambia |
| `Sql_un_tenant_no_puede_borrar_un_registro_de_otro` | B borra el ítem de A saltándose el filtro | `SaveChanges` lanza un error; el ítem sigue |
| `Sql_no_se_puede_crear_un_registro_para_otro_tenant` | B crea un ítem con `TenantId` de A | `SaveChanges` lanza un error |
| `Sql_el_tenant_se_asigna_automaticamente_al_guardar` | A crea un ítem sin indicar el tenant | Se guarda con el `TenantId` de A |
| `Sql_sin_tenant_resuelto_la_consulta_falla_en_vez_de_devolver_todo` | Consulta sin tenant | Falla con `TenantNotResolvedException` (falla cerrada) |
| `Mongo_un_tenant_no_ve_los_documentos_de_otro` | B lista y busca el documento de A | No lo ve |
| `Mongo_un_tenant_no_puede_sobrescribir_el_documento_de_otro` | B hace upsert con el mismo `_id` | MongoDB rechaza el `_id` duplicado; el documento de A no cambia |
| `Mongo_un_tenant_no_puede_borrar_el_documento_de_otro` | B borra el documento de A | No borra nada (`false`) |
| `Mongo_el_upsert_asigna_el_tenant_actual_aunque_el_documento_traiga_otro` | A guarda un documento que dice ser de B | Se guarda como de A |

1.3.2 Las pruebas de modificación y borrado usan `IgnoreQueryFilters()` a propósito. Simulan un error de programación que salta el filtro, y demuestran que la segunda barrera (la validación en `SaveChanges`) lo detiene.

## 1.4 Flujo CQRS (`CqrsFlowTests`)

1.4.1 Arranca la API real de `Sample` en memoria con `WebApplicationFactory<Program>`, conectada a los contenedores. Base de datos SQL `SalesSampleFlow` y base Mongo `salessample_flow`.

| Prueba | Pasos | Comprobaciones |
|---|---|---|
| `El_item_creado_llega_al_modelo_de_lectura_y_solo_lo_ve_su_tenant` | `POST` en el tenant A, luego `GET` repetido hasta 30 s | 201; el `GET` de A devuelve el ítem con nombre y precio exactos; el `GET` de B no lo devuelve; la fila de SQL tiene el tenant A; el outbox queda vacío; el documento de Mongo tiene el tenant A |
| `Una_peticion_sin_tenant_se_rechaza_con_400` | `GET` sin cabecera | 400 |
| `Un_comando_invalido_se_rechaza_con_400_y_no_genera_evento` | `POST` con nombre vacío y precio negativo | 400 con errores de `Name` y `Price`; no se guarda ninguna fila |

1.4.2 **Configuración de la API en las pruebas.** Se pasa por variables de entorno (`ConnectionStrings__WriteConnection`, `RabbitMq__Port`, etc.), que tienen precedencia sobre `appsettings.json` y están disponibles cuando `Program.cs` registra los servicios. Se borran al terminar la colección.

1.4.3 **Una sola API para todas las pruebas del flujo.** `SampleInfrastructureFixture.GetApiClientAsync()` crea el `WebApplicationFactory` la primera vez que se pide y lo reutiliza. Si cada prueba levantara su propia API, cada una tendría su propio bus de MassTransit consumiendo la misma cola, y RabbitMQ repartiría los eventos entre ellas. Con una API ya descartada, el evento se pierde hacia la cola de errores. Fue el fallo de la primera ejecución (ver [README](README.md), 1.6).

## 1.5 Cambio en los BuildingBlocks

1.5.1 Testcontainers publica RabbitMQ en un puerto aleatorio, y `AddMessaging` solo admitía el 5672. Se agregó la opción `RabbitMq:Port` (por defecto 5672). Docker Compose no la necesita.
