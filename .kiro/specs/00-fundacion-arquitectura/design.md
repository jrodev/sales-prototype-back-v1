# 1. Diseño del Spec 0: Fundación y arquitectura inicial

## 1.1 Introducción

1.1.1 Este documento describe cómo se cumplen los requisitos de `requirements.md`. La sección 1.16 enlaza cada requisito con su diseño.

1.1.2 Convención de nombres: la solución se llama `Sales`, y el espacio de nombres raíz es `Sales.*`.

## 1.2 Arquitectura general

1.2.1 Los clientes (portal y admin) llaman solo al Gateway. Los microservicios no publican puertos hacia el exterior de la red Docker.

```mermaid
flowchart LR
    C[Clientes: Portal / Admin] --> G[API Gateway YARP]
    G --> S1[Servicio A - instancia 1]
    G --> S2[Servicio A - instancia 2]
    S1 --> SQL[(SQL Server - escritura)]
    S1 --> R[(Redis - cache)]
    S1 --> M[(MongoDB - lectura)]
    S1 --> MQ{{RabbitMQ}}
    MQ --> S2
    S2 --> M
```

1.2.2 Cada microservicio es dueño de sus datos: tiene su propio esquema en SQL Server y sus propias colecciones en MongoDB. Ningún servicio lee las tablas de otro.

1.2.3 Los servicios se comunican por eventos de integración (RabbitMQ). Las llamadas HTTP directas entre servicios quedan fuera de este Spec.

## 1.3 Estructura del monorepo

1.3.1 Estructura de carpetas:

```
/
├── .github/workflows/        CI (ci.yml)
├── .kiro/                    specs y steering
├── src/
│   ├── BuildingBlocks/
│   │   ├── Sales.BuildingBlocks.Domain
│   │   ├── Sales.BuildingBlocks.Application
│   │   ├── Sales.BuildingBlocks.Infrastructure
│   │   └── Sales.BuildingBlocks.Web
│   ├── Gateway/
│   │   └── Sales.Gateway
│   └── Services/
│       └── Sample/
│           ├── Sales.Sample.Domain
│           ├── Sales.Sample.Application
│           ├── Sales.Sample.Infrastructure
│           ├── Sales.Sample.Api
│           └── Sales.Sample.Contracts
├── tests/
│   ├── Sales.BuildingBlocks.Tests
│   └── Sales.Sample.Tests
├── web/                      reservado para Angular y React
├── infra/
│   ├── docker-compose.yml
│   ├── docker-compose.override.yml
│   ├── .env.example
│   └── scripts/
├── docs/
├── Directory.Build.props
├── Directory.Packages.props
├── global.json
├── .editorconfig
├── .gitignore
└── Sales.sln
```

1.3.2 `Sample` es el servicio plantilla (criterio 1.4.1.5). Los servicios reales (Identity, Catalog, etc.) se crean copiando su estructura.

1.3.3 `Contracts` contiene solo los eventos de integración del servicio. Otros servicios pueden referenciar ese proyecto, y ningún otro proyecto del servicio.

## 1.4 Capas de cada microservicio

1.4.1 **Domain:** entidades, objetos de valor, eventos de dominio y reglas de negocio. No depende de ningún otro proyecto, salvo `BuildingBlocks.Domain`.

1.4.2 **Application:** comandos, consultas, handlers, validadores, interfaces de repositorio y de caché, y los modelos de lectura. Depende de Domain.

1.4.3 **Infrastructure:** EF Core, MongoDB, Redis, MassTransit y las implementaciones de las interfaces de Application. Depende de Application.

1.4.4 **Api:** controladores o *minimal APIs*, configuración de DI, middleware y `Program.cs`. Depende de Application e Infrastructure.

1.4.5 Las dependencias entre capas se verifican con pruebas de arquitectura (NetArchTest) en `Sales.BuildingBlocks.Tests`.

## 1.5 Componentes compartidos (BuildingBlocks)

1.5.1 **BuildingBlocks.Domain:** `Entity`, `AggregateRoot`, `ITenantEntity` (propiedad `TenantId`), `IDomainEvent`.

1.5.2 **BuildingBlocks.Application:**
- 1.5.2.1 `ICommand<T>` y `IQuery<T>`.
- 1.5.2.2 Comportamiento de MediatR `ValidationBehavior` (FluentValidation).
- 1.5.2.3 Comportamiento `LoggingBehavior`.
- 1.5.2.4 `ITenantContext` y `ICacheService`.

1.5.3 **BuildingBlocks.Infrastructure:**
- 1.5.3.1 `TenantDbContext` base con filtros globales y asignación automática de `TenantId`.
- 1.5.3.2 Implementación de `ICacheService` con Redis.
- 1.5.3.3 Extensiones de configuración de MassTransit (reintentos, outbox, inbox).
- 1.5.3.4 Base para repositorios de MongoDB con filtro por tenant.

1.5.4 **BuildingBlocks.Web:**
- 1.5.4.1 Middleware de tenant y de correlación.
- 1.5.4.2 Manejador global de errores con ProblemDetails.
- 1.5.4.3 Extensiones de health checks, Serilog y OpenTelemetry.

## 1.6 API Gateway

1.6.1 Se usa **YARP** (Yet Another Reverse Proxy), proyecto `Sales.Gateway`.

1.6.2 Las rutas se definen en `appsettings.json`: por ejemplo, `/api/sample/**` se enruta al clúster `sample`.

1.6.3 **Balanceo:** cada clúster lista sus instancias. Política `RoundRobin`. En Docker Compose, la resolución de nombres se hace con el DNS interno de Docker (varias réplicas con `deploy.replicas` o con `--scale`).

1.6.4 **Salud:** YARP usa health checks activos contra `/health/ready` de cada instancia. Una instancia que falla se retira del reparto hasta que se recupere.

1.6.5 **Correlación:** el Gateway genera `X-Correlation-Id` si la petición no lo trae, y lo reenvía a los servicios.

1.6.6 **Tenant:** en este Spec el cliente envía `X-Tenant-Id`, y el Gateway lo reenvía. En el Spec 1 el tenant se tomará del claim `tenant_id` del JWT, y el Gateway descartará cualquier `X-Tenant-Id` enviado por el cliente.

## 1.7 CQRS y flujo de eventos

1.7.1 Flujo de escritura y lectura:

```mermaid
sequenceDiagram
    participant C as Cliente
    participant A as Api
    participant H as Command Handler
    participant DB as SQL Server
    participant O as Outbox
    participant MQ as RabbitMQ
    participant P as Consumer
    participant M as MongoDB
    participant R as Redis
    C->>A: POST /items
    A->>H: CreateItemCommand
    H->>DB: guarda entidad + mensaje en outbox (misma transacción)
    O->>MQ: publica ItemCreatedIntegrationEvent
    MQ->>P: entrega el evento
    P->>M: upsert del modelo de lectura
    P->>R: invalida claves del tenant
    C->>A: GET /items
    A->>R: busca en caché
    A->>M: si no está, lee y guarda en caché
```

1.7.2 **Outbox transaccional:** se usa el outbox de MassTransit para EF Core. El evento se guarda en SQL Server en la misma transacción que la entidad y un proceso lo publica a RabbitMQ después. Así no se pierden eventos si el broker está caído.

1.7.3 **Inbox:** el inbox de MassTransit para EF Core registra los mensajes ya procesados. Esto evita procesar duplicados (criterio 1.4.6.3).

1.7.4 **Consultas:** los handlers de consulta nunca usan EF Core. Leen de MongoDB y, opcionalmente, de Redis.

1.7.5 **Consistencia:** el modelo de lectura es eventualmente consistente. Un `GET` inmediato después de un `POST` puede no mostrar aún el cambio. Esto se documenta en el README del servicio.

1.7.6 **Servicio plantilla:** `Sample` implementa la entidad `SampleItem` (Id, TenantId, Name, Price), con el comando `CreateSampleItem`, el evento `SampleItemCreated`, el consumidor que actualiza MongoDB y la consulta `GetSampleItems`.

## 1.8 Multi-tenancy

1.8.1 **Resolución:** el middleware lee `X-Tenant-Id`, valida que sea un GUID y lo guarda en `ITenantContext` (alcance por petición).

1.8.2 **Rechazo:** si falta o es inválido, responde 400 con ProblemDetails. Los endpoints `/health/*` quedan exentos.

1.8.3 **SQL Server:** `TenantDbContext` aplica `HasQueryFilter(e => e.TenantId == _tenant.TenantId)` a toda entidad que implemente `ITenantEntity`. En `SaveChanges`, asigna el `TenantId` a las entidades nuevas y bloquea modificar el `TenantId` de una existente.

1.8.4 **MongoDB:** el repositorio base agrega siempre el filtro `TenantId` y crea un índice compuesto que lo incluye. No se expone ningún método de consulta sin tenant.

1.8.5 **Redis:** las claves siguen el formato `{servicio}:{tenantId}:{recurso}:{id}`.

1.8.6 **Eventos:** `TenantId` y `CorrelationId` viajan en las cabeceras del mensaje de MassTransit. El consumidor restaura el contexto de tenant antes de ejecutar su lógica.

1.8.7 **Seguridad:** los servicios solo son accesibles por el Gateway dentro de la red Docker. Esto es necesario mientras el tenant se tome de una cabecera sin firmar, y deja de ser el único control cuando exista el JWT (Spec 1).

## 1.9 Persistencia

1.9.1 **SQL Server:** un solo servidor, una base de datos por servicio o un esquema por servicio. Para la plantilla: base `SalesSample`. Migraciones con EF Core, ubicadas en `Infrastructure`.

1.9.2 **Migraciones automáticas:** al iniciar, el servicio aplica las migraciones pendientes solo cuando `ApplyMigrationsOnStartup=true` (por defecto verdadero en Development y en el entorno de pruebas).

1.9.3 **Réplica de lectura:** `Sample` define dos cadenas de conexión, `WriteConnection` y `ReadConnection`. Si `ReadConnection` no está configurada, usa `WriteConnection`. Así las lecturas pueden apuntar a una réplica sin cambiar la lógica (criterio 1.4.4.5).

1.9.4 **Decisión sobre la réplica local:** una réplica real de SQL Server en contenedores exige Always On con autenticación y configuración adicionales, y consume mucha memoria. No es viable dentro de los 8 GB de la VM. El diseño documentado (criterio 1.4.4.4) es: en producción, Always On Availability Groups con réplica secundaria legible, y `ReadConnection` apuntando al *listener* con `ApplicationIntent=ReadOnly`. Localmente, ambas cadenas apuntan al mismo servidor.

1.9.5 **MongoDB:** se ejecuta como replica set de un nodo (`rs0`). Esto habilita transacciones y *change streams*, y deja el código listo para un replica set de varios nodos en producción.

1.9.6 **Redis:** una instancia. La caché solo guarda datos reconstruibles, así que no se necesita persistencia.

## 1.10 Mensajería

1.10.1 MassTransit con RabbitMQ. Los nombres de endpoint usan `kebab-case` con el prefijo del servicio.

1.10.2 **Reintentos:** reintento exponencial (por ejemplo, 5 intentos, de 1 s a 30 s). Si se agotan, el mensaje pasa a la cola `<endpoint>_error`.

1.10.3 **Cola de errores:** se deja visible en el panel de administración de RabbitMQ. La reproducción manual de mensajes queda como procedimiento documentado en el README.

1.10.4 **Contratos:** los eventos son registros inmutables (`record`) en el proyecto `Contracts`, con `EventId`, `OccurredOn` y `TenantId`.

## 1.11 Observabilidad y errores

1.11.1 **Logs:** Serilog con salida a consola en formato JSON. El contexto incluye `TenantId`, `CorrelationId` y nombre del servicio.

1.11.2 **Trazas y métricas:** OpenTelemetry (ASP.NET Core, HttpClient, EF Core, MassTransit y Redis), exportadas por OTLP al panel **.NET Aspire Dashboard** en contenedor. Un solo contenedor muestra logs, trazas y métricas.

1.11.3 **Health checks:**
- 1.11.3.1 `/health/live`: el proceso está vivo, sin comprobar dependencias.
- 1.11.3.2 `/health/ready`: comprueba SQL Server, MongoDB, Redis y RabbitMQ.

1.11.4 **Errores:** un middleware convierte las excepciones en ProblemDetails. Los errores de validación devuelven 400 con la lista de campos. Los errores no controlados devuelven 500 sin exponer detalles internos, y registran la traza en el log.

## 1.12 Despliegue y entornos

### 1.12.1 Docker Compose

1.12.1.1 `docker-compose.yml` define la infraestructura y los servicios. `docker-compose.override.yml` añade las opciones de desarrollo (puertos publicados, volúmenes).

1.12.1.2 Perfiles de Compose:
- 1.12.1.2.1 `infra`: solo SQL Server, MongoDB, Redis, RabbitMQ y el panel de observabilidad.
- 1.12.1.2.2 `core`: `infra` más Gateway y una instancia de `Sample`. Es el perfil reducido (criterio 1.4.11.10).
- 1.12.1.2.3 `full`: `core` con dos réplicas de `Sample`, para probar el balanceo.

1.12.1.3 Solo se publican hacia el host: el Gateway, el panel de RabbitMQ y el panel de observabilidad. En el perfil de desarrollo también se pueden publicar los puertos de las bases de datos, para usar herramientas de administración.

### 1.12.2 Límites de memoria

1.12.2.1 Presupuesto para la VM de 8 GB:

| Contenedor | Límite |
|---|---|
| SQL Server | 2048 MB |
| MongoDB | 512 MB |
| Redis | 256 MB |
| RabbitMQ | 512 MB |
| Aspire Dashboard | 256 MB |
| Gateway | 256 MB |
| Sample (2 réplicas) | 2 × 256 MB |
| **Total** | **4352 MB** |

1.12.2.2 El resto (unos 3,5 GB) queda para el sistema operativo, el compilador de imágenes y los servicios futuros. Cuando se agreguen servicios, este presupuesto se revisa en cada Spec.

### 1.12.3 Dockerfiles

1.12.3.1 Cada servicio usa un Dockerfile de varias etapas (SDK para compilar, runtime de ASP.NET para ejecutar), con usuario sin privilegios.

1.12.3.2 La versión de .NET se recibe con `ARG DOTNET_VERSION=9.0`, y el valor se define en `.env`.

1.12.3.3 Las imágenes son `linux/amd64`. Las dos laptops y la VM se asumen x64. Si alguna fuera ARM, se ajusta la plataforma en Compose.

### 1.12.4 Configuración y secretos

1.12.4.1 En el repositorio solo se guarda `.env.example`, con valores de ejemplo. Cada equipo crea su `.env`, que `.gitignore` excluye.

1.12.4.2 La configuración se lee con el orden estándar de .NET: `appsettings.json`, variables de entorno y, en desarrollo local fuera de Docker, user-secrets.

1.12.4.3 Las contraseñas de SQL Server, MongoDB y RabbitMQ salen de variables de entorno. Ninguna está escrita en el código.

### 1.12.5 Despliegue en la VM Ubuntu 22.04

1.12.5.1 Requisitos: Docker Engine, plugin de Compose y Git.

1.12.5.2 Procedimiento: `git pull`, copiar `.env.example` a `.env` la primera vez, y ejecutar `infra/scripts/deploy.sh <perfil>`, que hace `docker compose --profile <perfil> up -d --build`.

1.12.5.3 Red de VirtualBox: modo *Bridged* (la VM obtiene IP propia en la red) o NAT con reenvío de puertos del Gateway y de los paneles. El README explica ambos.

1.12.5.4 SQL Server en contenedor necesita al menos 2 GB de RAM. Si la VM tiene menos, la plataforma no arranca. El script `deploy.sh` verifica la memoria disponible antes de iniciar.

1.12.5.5 El script `infra/scripts/deploy.ps1` ofrece lo mismo en Windows, para la laptop con Docker Desktop.

## 1.13 Integración continua

1.13.1 Archivo `.github/workflows/ci.yml`, ejecutado en cada *push* y *pull request*.

1.13.2 Pasos: restaurar, compilar, ejecutar pruebas, y construir las imágenes Docker sin publicarlas.

1.13.3 La versión de .NET se lee de `global.json`, para que el CI y la máquina local coincidan.

## 1.14 Estrategia de pruebas

1.14.1 El requisito 1.4.7.6 y el pipeline 1.4.10.1 exigen pruebas, y se limitan a lo siguiente:

1.14.2 **Arquitectura:** las dependencias entre capas (criterio 1.4.1.3).

1.14.3 **Aislamiento de tenant:** una prueba de integración con Testcontainers (SQL Server y MongoDB) comprueba que un tenant no lee datos de otro, ni en SQL ni en MongoDB (criterio 1.4.7.6).

1.14.4 **Flujo CQRS:** una prueba de integración con Testcontainers (SQL Server, MongoDB y RabbitMQ) recorre comando, evento, modelo de lectura y consulta (criterio 1.4.3.6).

1.14.5 Las pruebas de integración necesitan Docker en el equipo y en el runner de GitHub Actions. Las de arquitectura no lo necesitan.

## 1.15 Gestión de la versión de .NET

1.15.1 `Directory.Build.props` define `TargetFramework`, `Nullable`, `ImplicitUsings` y `TreatWarningsAsErrors` para todos los proyectos.

1.15.2 `global.json` fija el SDK 9.0.x con `rollForward: latestFeature`.

1.15.3 `Directory.Packages.props` centraliza las versiones de paquetes (`ManagePackageVersionsCentrally`).

1.15.4 Para migrar a otra versión: cambiar `TargetFramework`, `global.json` y `DOTNET_VERSION` en `.env`, actualizar los paquetes que dependan de la versión (EF Core, ASP.NET Core) y ejecutar el CI.

## 1.16 Trazabilidad de requisitos

| Requisito | Sección del diseño |
|---|---|
| 1.4.1 Estructura de la solución | 1.3, 1.4, 1.15 |
| 1.4.2 Gateway y balanceo | 1.6 |
| 1.4.3 CQRS | 1.7 |
| 1.4.4 Persistencia | 1.9 |
| 1.4.5 Caché con Redis | 1.5.3.2, 1.7.4, 1.8.5 |
| 1.4.6 Mensajería | 1.7.2, 1.7.3, 1.10 |
| 1.4.7 Multi-tenancy | 1.8, 1.14.3 |
| 1.4.8 Observabilidad y errores | 1.11 |
| 1.4.9 Entorno local | 1.12 |
| 1.4.10 Integración continua | 1.13 |
| 1.4.11 Despliegue en Linux | 1.12.1 a 1.12.5 |

## 1.17 Riesgos y decisiones abiertas

1.17.1 **Licencias de paquetes:** según anuncios públicos de 2025, versiones recientes de MediatR y de MassTransit (a partir de la 9) pasan a licencia comercial. Para evitar costos, el diseño fija **MediatR 12.x** y **MassTransit 8.x**. Hay que verificar los términos vigentes al implementar, y la alternativa es implementar el mediador propio o usar otra librería.

1.17.2 **Soporte de .NET 9:** terminó el 10 de noviembre de 2026. El diseño de la sección 1.15 reduce el costo de migrar.

1.17.3 **Memoria de la VM:** el presupuesto de la sección 1.12.2 deja poco margen para servicios nuevos. Si crece, hay que ampliar la VM o usar perfiles.

1.17.4 **Consistencia eventual:** el modelo de lectura puede retrasarse unos segundos respecto a la escritura (sección 1.7.5). Los frontends deben tenerlo en cuenta.

1.17.5 **Tenant por cabecera:** es un mecanismo provisional hasta el Spec 1 (sección 1.8.7).

1.17.6 **Réplica de SQL Server:** solo queda documentada, sin implementar (sección 1.9.4).
