# 1. Infraestructura de `Sample`

## 1.1 Mapa de archivos

1.1.1 Ubicación: `src/Services/Sample/Sales.Sample.Infrastructure/`.

| Carpeta | Archivo | Contenido |
|---|---|---|
| `Persistence` | `SampleDbContext.cs` | Contexto de escritura y contexto de solo lectura |
| `Persistence` | `SampleItemConfiguration.cs` | Mapeo de la tabla `SampleItems` |
| `Persistence` | `SampleItemWriteRepository.cs` | Repositorio de escritura |
| `Persistence` | `SampleDbContextFactory.cs` | Fábrica para las herramientas de EF Core |
| `Persistence/Migrations` | `..._InitialCreate.cs` y otros | Migración inicial |
| `Mongo` | `SampleItemReadRepository.cs` | Repositorio del modelo de lectura |
| `Messaging` | `SampleItemCreatedConsumer.cs` | Consumidor del evento |
| (raíz) | `SampleInfrastructureExtensions.cs` | `AddSampleInfrastructure` |
| (raíz) | `SampleInfrastructureInitializer.cs` | Migraciones e índices al arrancar |

## 1.2 SQL Server

1.2.1 `SampleDbContext` hereda de `TenantDbContext`. En `OnModelCreating`:
1. Aplica las configuraciones del ensamblado (`SampleItemConfiguration`).
2. Agrega las tablas de MassTransit (inbox y outbox).
3. Llama al final a `base.OnModelCreating`, que aplica el filtro por tenant.

1.2.2 Tabla `SampleItems`: `Id` (clave, la genera la aplicación), `TenantId` (con índice), `Name` (obligatorio, 200), `Price` (precisión 18,2) y `CreatedOn`.

1.2.3 La lista de eventos de dominio de la entidad no se guarda.

## 1.3 Contexto de solo lectura (réplica)

1.3.1 `SampleReadDbContext` reutiliza el modelo de `SampleDbContext` con su propia cadena:

| Cadena | Uso |
|---|---|
| `WriteConnection` | `SampleDbContext` (obligatoria) |
| `ReadConnection` | `SampleReadDbContext`. Si no se define, usa `WriteConnection` |

1.3.2 No rastrea cambios y lanza un error si se intenta guardar.

1.3.3 Cumple el criterio 1.4.4.5 (lecturas redirigibles a una réplica sin cambiar la lógica). Hoy ninguna consulta lo usa, porque `GetSampleItems` lee de MongoDB. Queda como patrón para las consultas que deban leer de SQL Server, como reportes.

## 1.4 Migración inicial

1.4.1 Generada con:

```powershell
dotnet tool run dotnet-ef migrations add InitialCreate `
  --project src/Services/Sample/Sales.Sample.Infrastructure `
  --startup-project src/Services/Sample/Sales.Sample.Api `
  --context SampleDbContext --output-dir Persistence/Migrations
```

1.4.2 Crea las tablas `SampleItems`, `InboxState`, `OutboxState` y `OutboxMessage`, con sus índices, incluido `IX_SampleItems_TenantId`.

1.4.3 La herramienta `dotnet-ef` 9.0.23 se instaló como herramienta local del repositorio (`.config/dotnet-tools.json`). En otra laptop se instala con `dotnet tool restore`.

1.4.4 `SampleDbContextFactory` permite crear migraciones sin conexión a una base de datos. Usa una cadena ficticia y un tenant vacío, que no se evalúan al generar la migración.

## 1.5 Migraciones e índices al arrancar

1.5.1 `SampleInfrastructureInitializer.InitializeAsync` se ejecuta en `Program.cs` antes de aceptar peticiones:
- 1.5.1.1 Si `ApplyMigrationsOnStartup` es verdadero, aplica las migraciones pendientes.
- 1.5.1.2 Crea el índice por `TenantId` en la colección `sample_items` de MongoDB.

1.5.2 Cada paso se reintenta hasta 12 veces, con 5 segundos de espera, porque en Docker las bases de datos pueden tardar en estar listas. Si se agotan los intentos, el servicio no arranca.

1.5.3 `ApplyMigrationsOnStartup` es `false` en `appsettings.json` y `true` en `appsettings.Development.json`. En los contenedores se activará por variable de entorno (grupo 5).

1.5.4 Con dos réplicas del servicio, ambas intentarían migrar a la vez. EF Core 9 bloquea la base de datos durante la migración, de modo que la segunda espera. Se comprobará en el grupo 10 con el perfil `full`.

## 1.6 MongoDB

1.6.1 `SampleItemReadRepository` hereda de `MongoTenantRepository<SampleItemReadModel>`. Colección: `sample_items`.

1.6.2 El precio se guarda como `Decimal128`, para que MongoDB pueda compararlo y ordenarlo sin perder precisión. Se configura con un `BsonClassMap` al cargar la clase.

## 1.7 Consumidor `SampleItemCreatedConsumer`

1.7.1 El tenant ya viene fijado por `TenantConsumeFilter`. El consumidor:
1. Comprueba que el `TenantId` del cuerpo coincide con el de la cabecera. Si no, falla.
2. Hace upsert del documento en MongoDB.
3. Incrementa en Redis la versión `sample:{tenantId}:items:version`. Las consultas siguientes usan una clave nueva, y la lista anterior expira sola. Hasta el grupo 7 se borraban las claves por prefijo, ver [07-pruebas/correccion-cache.md](../07-pruebas/correccion-cache.md).

1.7.2 Es idempotente: si el mensaje llega dos veces, el upsert deja el mismo documento. Además, el inbox de MassTransit descarta los duplicados.

1.7.3 Nombre de su cola en RabbitMQ: prefijo del servicio y nombre del consumidor en kebab-case (por ejemplo, `sample-sample-item-created`). El nombre exacto se confirmará en el grupo 6.

## 1.8 Registro de dependencias

1.8.1 `AddSampleInfrastructure(configuración)` registra los dos contextos de EF Core, los repositorios, MongoDB, Redis y la mensajería (`AddMessaging<SampleDbContext>` con el nombre de servicio `sample`).

1.8.2 Cadenas de conexión requeridas: `WriteConnection`, `Mongo` y `Redis`. Opcional: `ReadConnection`. Además, la sección `RabbitMq` y `Mongo:Database`.
