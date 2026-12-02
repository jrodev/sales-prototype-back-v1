# 1. Tareas del Spec 0: Fundación y arquitectura inicial

## 1.1 Convenciones

1.1.1 Cada tarea indica los criterios de `requirements.md` que cumple (campo "Requisitos") y las secciones de `design.md` que aplica (campo "Diseño").

1.1.2 Las tareas se ejecutan en orden. Cada grupo termina con algo que compila o se puede ejecutar.

1.1.3 Las tareas de pruebas (grupo 7) existen porque los requisitos 1.4.1.3, 1.4.3.6 y 1.4.7.6 las exigen.

1.1.4 Al terminar cada grupo se documenta en `docs/<NN-nombre-del-grupo>/` (archivos `.md` numerados) y se genera el HTML con `npm.cmd run build` en `tools/docs`. Es parte de la definición de terminado de todos los grupos. Los grupos 0 a 2 ya están documentados.

## 1.2 Lista de tareas

- [x] 1. Repositorio y solución base
  - [x] 1.1 Crear `.gitignore`, `.editorconfig` y la solución `Sales.sln` en la raíz.
    - Requisitos: 1.4.1.4. Diseño: 1.3.
  - [x] 1.2 Crear `Directory.Build.props` (TargetFramework net9.0, Nullable, ImplicitUsings, TreatWarningsAsErrors), `global.json` (SDK 9.0.x, rollForward latestFeature) y `Directory.Packages.props` (gestión central de paquetes).
    - Requisitos: 1.4.1.6, 1.4.1.7, 1.4.1.9. Diseño: 1.15.
  - [x] 1.3 Crear la estructura de carpetas `src/`, `tests/`, `web/`, `infra/` y `docs/`.
    - Requisitos: 1.4.1.1. Diseño: 1.3.1.

- [x] 2. Componentes compartidos (BuildingBlocks)
  - [x] 2.1 Crear `Sales.BuildingBlocks.Domain` con `Entity`, `AggregateRoot`, `ITenantEntity` e `IDomainEvent`.
    - Requisitos: 1.4.1.2, 1.4.7.3. Diseño: 1.5.1.
  - [x] 2.2 Crear `Sales.BuildingBlocks.Application` con `ICommand`, `IQuery`, `ValidationBehavior`, `LoggingBehavior`, `ITenantContext` e `ICacheService`.
    - Requisitos: 1.4.3.1, 1.4.3.5, 1.4.5.1, 1.4.7.1. Diseño: 1.5.2.
  - [x] 2.3 Crear `Sales.BuildingBlocks.Infrastructure`:
    - [x] 2.3.1 `TenantDbContext` con filtros globales y asignación automática de `TenantId`.
      - Requisitos: 1.4.7.3, 1.4.7.5. Diseño: 1.8.3.
    - [x] 2.3.2 `RedisCacheService` con expiración y claves `{servicio}:{tenantId}:{recurso}:{id}`.
      - Requisitos: 1.4.5.1 a 1.4.5.4. Diseño: 1.8.5.
    - [x] 2.3.3 Repositorio base de MongoDB con filtro obligatorio por `TenantId` e índice compuesto.
      - Requisitos: 1.4.7.4. Diseño: 1.8.4.
    - [x] 2.3.4 Extensión de MassTransit: RabbitMQ, outbox, inbox, reintento exponencial, cola de errores y cabeceras de `TenantId` y `CorrelationId`.
      - Requisitos: 1.4.6.1 a 1.4.6.4. Diseño: 1.7.2, 1.7.3, 1.8.6, 1.10.
  - [x] 2.4 Crear `Sales.BuildingBlocks.Web`:
    - [x] 2.4.1 Middleware de correlación y de tenant (400 si falta o es inválido, con `/health/*` exento).
      - Requisitos: 1.4.7.1, 1.4.7.2, 1.4.2.4. Diseño: 1.8.1, 1.8.2.
    - [x] 2.4.2 Manejador global de errores con ProblemDetails.
      - Requisitos: 1.4.8.3. Diseño: 1.11.4.
    - [x] 2.4.3 Extensiones de Serilog (JSON, con `TenantId` y `CorrelationId`), OpenTelemetry (OTLP) y health checks (`/health/live` y `/health/ready`).
      - Requisitos: 1.4.8.1, 1.4.8.2, 1.4.8.4. Diseño: 1.11.1 a 1.11.3.

- [x] 3. Servicio plantilla `Sample`
  - [x] 3.1 Crear `Sales.Sample.Domain` con la entidad `SampleItem` (Id, TenantId, Name, Price).
    - Requisitos: 1.4.1.2, 1.4.1.5. Diseño: 1.7.6.
  - [x] 3.2 Crear `Sales.Sample.Contracts` con el evento `SampleItemCreated`.
    - Requisitos: 1.4.6.4. Diseño: 1.3.3, 1.10.4.
  - [x] 3.3 Crear `Sales.Sample.Application`:
    - [x] 3.3.1 Comando `CreateSampleItem` con su validador y su handler.
      - Requisitos: 1.4.3.1, 1.4.3.2, 1.4.3.5. Diseño: 1.7.
    - [x] 3.3.2 Consulta `GetSampleItems` con caché, leyendo del modelo de lectura.
      - Requisitos: 1.4.3.3, 1.4.5.2. Diseño: 1.7.4.
    - [x] 3.3.3 Interfaces de repositorio de escritura y de lectura.
      - Requisitos: 1.4.1.3. Diseño: 1.4.2.
  - [x] 3.4 Crear `Sales.Sample.Infrastructure`:
    - [x] 3.4.1 `DbContext` de EF Core con `WriteConnection` y `ReadConnection`, y la migración inicial.
      - Requisitos: 1.4.4.1, 1.4.4.5. Diseño: 1.9.1, 1.9.3.
    - [x] 3.4.2 Aplicación automática de migraciones al iniciar (`ApplyMigrationsOnStartup`).
      - Requisitos: 1.4.4.3. Diseño: 1.9.2.
    - [x] 3.4.3 Repositorio de lectura en MongoDB.
      - Requisitos: 1.4.4.2. Diseño: 1.9.5.
    - [x] 3.4.4 Consumidor de `SampleItemCreated` que hace upsert del modelo de lectura e invalida la caché del tenant.
      - Requisitos: 1.4.3.4, 1.4.5.4, 1.4.6.3. Diseño: 1.7.1.
  - [x] 3.5 Crear `Sales.Sample.Api` con los endpoints `POST /api/sample/items` y `GET /api/sample/items`, el registro de dependencias y el uso de los componentes de `BuildingBlocks.Web`.
    - Requisitos: 1.4.3.6, 1.4.8.2. Diseño: 1.4.4.

- [x] 4. API Gateway
  - [x] 4.1 Crear `Sales.Gateway` con YARP, la ruta `/api/sample/**` y el clúster `sample` con política RoundRobin.
    - Requisitos: 1.4.2.1, 1.4.2.2. Diseño: 1.6.1 a 1.6.3.
  - [x] 4.2 Configurar health checks activos hacia `/health/ready` de cada instancia.
    - Requisitos: 1.4.2.3. Diseño: 1.6.4.
  - [x] 4.3 Generar y propagar `X-Correlation-Id`, y reenviar `X-Tenant-Id`.
    - Requisitos: 1.4.2.4. Diseño: 1.6.5, 1.6.6.

- [ ] 5. Infraestructura y contenedores
  - [ ] 5.1 Crear Dockerfiles de varias etapas para `Sample` y `Gateway`, con `ARG DOTNET_VERSION` y usuario sin privilegios.
    - Requisitos: 1.4.9.2, 1.4.1.8. Diseño: 1.12.3.
  - [ ] 5.2 Crear `infra/docker-compose.yml` con SQL Server, MongoDB (replica set `rs0` de un nodo, con su inicialización), Redis, RabbitMQ y Aspire Dashboard, con los límites de memoria de 1.12.2.
    - Requisitos: 1.4.9.1, 1.4.11.1, 1.4.11.9. Diseño: 1.9.5, 1.12.1, 1.12.2.
  - [ ] 5.3 Añadir al Compose los servicios `gateway` y `sample`, con los perfiles `infra`, `core` y `full` (este último con dos réplicas de `Sample`).
    - Requisitos: 1.4.2.2, 1.4.11.6, 1.4.11.10. Diseño: 1.12.1.2.
  - [ ] 5.4 Crear `docker-compose.override.yml` para desarrollo y `infra/.env.example` con todas las variables (versión de .NET, contraseñas, puertos).
    - Requisitos: 1.4.9.3, 1.4.11.3, 1.4.11.8. Diseño: 1.12.4.
  - [ ] 5.5 Crear `infra/scripts/deploy.sh` (con verificación de memoria) y `deploy.ps1`.
    - Requisitos: 1.4.11.3, 1.4.11.7. Diseño: 1.12.5.

- [ ] 6. Punto de control: ejecución local
  - [ ] 6.1 Compilar la solución con un único comando y levantar el perfil `core` en la laptop con Docker Desktop.
    - Requisitos: 1.4.1.4, 1.4.9.1. Diseño: 1.12.1.
  - [ ] 6.2 Verificar manualmente el flujo completo con el Gateway: crear un ítem con `X-Tenant-Id`, consultarlo, comprobar que otro tenant no lo ve y que una petición sin tenant devuelve 400.
    - Requisitos: 1.4.3.6, 1.4.7.2, 1.4.7.6.
  - [ ] 6.3 Si hay dudas o fallos, consultar al usuario antes de continuar.

- [ ] 7. Pruebas exigidas por los requisitos
  - [ ] 7.1 Prueba de arquitectura (NetArchTest) que verifique las dependencias entre capas.
    - Requisitos: 1.4.1.3. Diseño: 1.4.5, 1.14.2.
  - [ ] 7.2 Prueba de integración (Testcontainers) de aislamiento de tenant en SQL Server y en MongoDB.
    - Requisitos: 1.4.7.6. Diseño: 1.14.3.
  - [ ] 7.3 Prueba de integración (Testcontainers) del flujo comando, evento, modelo de lectura y consulta.
    - Requisitos: 1.4.3.6. Diseño: 1.14.4.

- [ ] 8. Integración continua
  - [ ] 8.1 Crear `.github/workflows/ci.yml`: restaurar, compilar, probar y construir las imágenes Docker sin publicarlas, leyendo la versión de .NET de `global.json`.
    - Requisitos: 1.4.10.1 a 1.4.10.3. Diseño: 1.13.

- [ ] 9. Documentación y despliegue de pruebas
  - [ ] 9.1 Escribir el `README.md` raíz: cómo compilar, levantar, probar y detener el entorno, y la consistencia eventual del modelo de lectura.
    - Requisitos: 1.4.9.4. Diseño: 1.7.5.
  - [ ] 9.2 Escribir `docs/despliegue-vm.md`: requisitos mínimos de la VM, instalación de Docker en Ubuntu 22.04, red de VirtualBox (Bridged y NAT), actualización con `git pull`, límites de memoria y procedimiento para reprocesar la cola de errores.
    - Requisitos: 1.4.11.4, 1.4.11.5, 1.4.11.9. Diseño: 1.12.5, 1.10.3.
  - [ ] 9.3 Documentar el procedimiento de migración de versión de .NET.
    - Requisitos: 1.4.1.9. Diseño: 1.15.4.
  - [ ] 9.4 Documentar el diseño de la réplica de lectura de SQL Server para producción.
    - Requisitos: 1.4.4.4. Diseño: 1.9.4.

- [ ] 10. Punto de control final
  - [ ] 10.1 Desplegar el perfil `full` en la VM Ubuntu y comprobar el balanceo entre las dos réplicas de `Sample`.
    - Requisitos: 1.4.11.1, 1.4.11.6.
  - [ ] 10.2 Confirmar que el CI de GitHub pasa en verde.
    - Requisitos: 1.4.10.1.
  - [ ] 10.3 Actualizar la sección 1.6 de `.kiro/steering/proyecto.md` y cerrar el Spec 0.
