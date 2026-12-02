# 1. Verificación de datos y reproceso de errores

## 1.1 Propósito

1.1.1 La prueba de humo solo ve la API. Este documento recoge lo que se comprobó directamente en cada almacén, con `docker compose exec`, después de la segunda ejecución de la prueba.

## 1.2 SQL Server

```sql
SELECT TenantId, COUNT(*) FROM SalesSample.dbo.SampleItems GROUP BY TenantId;
SELECT COUNT(*) FROM SalesSample.dbo.OutboxMessage;
SELECT COUNT(*) FROM SalesSample.dbo.InboxState;
SELECT MigrationId FROM SalesSample.dbo.__EFMigrationsHistory;
```

| Consulta | Resultado | Interpretación |
|---|---|---|
| Filas por tenant | Tenant A: 2 filas | Una por cada ejecución de la prueba. El tenant B no tiene filas |
| `OutboxMessage` | 0 | Todos los eventos guardados por el outbox ya se publicaron |
| `InboxState` | 2 | El inbox registró los dos mensajes recibidos |
| Migraciones | `20261202002555_InitialCreate` | Se aplicó al arrancar |

1.2.1 Se ejecutó con `sqlcmd` dentro del contenedor, pasando la contraseña por la variable `SQLCMDPASSWORD`, para que no aparezca en la línea de comandos.

## 1.3 MongoDB

| Comprobación | Resultado |
|---|---|
| Documentos por tenant en `salessample.sample_items` | Tenant A: 1 documento (antes del reproceso) y 2 (después) |
| Tipo de `TenantId` | Binario de subtipo 4 (UUID estándar), por la corrección del grupo 6 |
| Tipo de `Price` | `Decimal128` con valor 25.90 |
| Índices | `_id_` y `TenantId_1` |

## 1.4 Redis

```text
sample:11111111111111111111111111111111:items
sample:22222222222222222222222222222222:items
```

1.4.1 Hay una clave por tenant, con el formato `{servicio}:{tenant sin guiones}:{recurso}`. La del tenant B existe porque su consulta (P8) guardó una lista vacía en caché. Así se confirma que la caché no mezcla tenants.

## 1.5 RabbitMQ

| Cola | Mensajes | Consumidores | Rol |
|---|---|---|---|
| `sample-sample-item-created` | 0 | 1 | Cola del consumidor `SampleItemCreatedConsumer` |
| `sample-sample-item-created_error` | 1 | 0 | Mensaje de la primera ejecución, que falló por el error de `Guid` |

1.5.1 El mensaje en la cola de errores es la prueba práctica del criterio 1.4.6.2: tras agotar los reintentos, el mensaje no se pierde ni bloquea la cola, sino que pasa a `_error`.

## 1.6 Reproceso de la cola de errores

1.6.1 Una vez corregido el error, el mensaje se puede volver a procesar. Se probó el procedimiento con el plugin **shovel** de RabbitMQ, que mueve los mensajes de una cola a otra.

```mermaid
flowchart LR
    E[sample-sample-item-created_error<br/>1 mensaje] -->|shovel reprocesar-sample| Q[sample-sample-item-created]
    Q --> C[SampleItemCreatedConsumer]
    C --> M[(MongoDB<br/>1 → 2 documentos)]
```

1.6.2 Pasos:

1. Habilitar el plugin (una sola vez por instalación):

```powershell
docker compose -f infra/docker-compose.yml exec rabbitmq rabbitmq-plugins enable rabbitmq_shovel rabbitmq_shovel_management
```

2. Crear el shovel con la API del panel. Se borra la cola de origen al vaciarse (`src-delete-after: queue-length`):

```powershell
$cred = Get-Credential   # usuario y clave de RabbitMQ de infra/.env
$body = @{ value = @{
  'src-protocol'='amqp091'; 'src-uri'='amqp://'; 'src-queue'='sample-sample-item-created_error'
  'dest-protocol'='amqp091'; 'dest-uri'='amqp://'; 'dest-queue'='sample-sample-item-created'
  'src-delete-after'='queue-length' } } | ConvertTo-Json -Depth 3
Invoke-RestMethod -Method Put -Uri 'http://localhost:15672/api/parameters/shovel/%2F/reprocesar-sample' `
  -Credential $cred -ContentType 'application/json' -Body $body
```

3. Comprobar que la cola de errores quedó en 0 y eliminar el shovel:

```powershell
Invoke-RestMethod -Method Delete -Uri 'http://localhost:15672/api/parameters/shovel/%2F/reprocesar-sample' -Credential $cred
```

1.6.3 También se puede hacer desde el panel de RabbitMQ (`http://localhost:15672`), en la pestaña de la cola de errores, opción **Move messages**, una vez habilitado el plugin.

1.6.4 Resultado: la cola de errores quedó en 0 mensajes, y MongoDB pasó de 1 a 2 documentos, uno por cada fila de SQL Server. Los dos almacenes quedaron consistentes.

1.6.5 **Problema encontrado.** El primer intento usó `rabbitmqctl set_parameter` con el JSON en la línea de comandos. Windows PowerShell 5.1 elimina las comillas dobles al pasar argumentos a programas externos, y el shovel no se creó. Por eso el procedimiento usa la API HTTP. En la VM (bash), `rabbitmqctl` con el JSON entre comillas simples funciona sin ese problema.

1.6.6 Antes de reprocesar hay que corregir la causa del error. Si no, los mensajes vuelven a la cola de errores tras los reintentos.

## 1.7 Observabilidad

| Comprobación | Resultado |
|---|---|
| Receptor OTLP | Escuchando en gRPC (18889) y HTTP (18890) |
| Interfaz | `http://localhost:18888`, con token de acceso en los logs |
| Errores de exportación en `sample` | Ninguno |
| Trazas visibles en el panel | No comprobado (README, 1.9.1) |
