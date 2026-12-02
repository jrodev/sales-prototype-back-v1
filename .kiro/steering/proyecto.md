# 1. Contexto del proyecto: plataforma de ventas

## 1.1 Preferencias de trabajo

1.1.1 Los documentos y las respuestas se escriben en español.

1.1.2 Todo documento (specs, steering, README) lleva numeración jerárquica en títulos, subtítulos, párrafos y subpárrafos (por ejemplo, 2.3.1), para poder referenciarlos por número.

1.1.3 El trabajo avanza por Specs, uno por entregable usable, al estilo Scrum.

1.1.4 No se agregan pruebas automáticas ni funcionalidades que no estén en el Spec vigente, salvo que un requisito las exija.

1.1.5 El usuario trabaja en dos laptops (una con Docker Desktop y otra con VirtualBox). El contexto del chat no se comparte entre ellas. Las decisiones deben quedar escritas en `.kiro/specs/` y en este archivo.

1.1.6 Documentación continua: al terminar cada grupo de tareas se crea o actualiza su carpeta en `docs/` (por ejemplo, `docs/03-servicio-sample/`) con archivos `.md` numerados que detallan qué se hizo, por qué, cómo se verificó y qué falta verificar. Luego se genera el HTML con diseño ejecutando `npm.cmd run build` en `tools/docs` y se actualiza la tabla de `docs/README.md`. No se editan los `.html` a mano.

1.1.7 Al informar el resultado de un grupo se distingue lo que solo compila de lo que se probó en ejecución.

1.1.8 En esta laptop, la terminal tarda en devolver la salida y la política de ejecución bloquea los `.ps1` (usar `npm.cmd`, no `npm`). Conviene escribir los resultados largos en un archivo temporal, leerlo y borrarlo. Para servidores de prueba en segundo plano, usar `Start-Job` y `Stop-Job`: cerrar la terminal no siempre detiene el proceso.

## 1.2 Descripción

1.2.1 Plataforma de ventas de productos y servicios, B2B y B2C, para varias empresas (multi-tenant).

1.2.2 Backend con arquitectura de microservicios. Dos frontends: portal público en Angular con SSR (SEO) y administración en React (roles, permisos, configuración, promociones, facturación).

## 1.3 Stack

1.3.1 Backend: .NET 9 con C#. .NET 9 salió de soporte el 10 de noviembre de 2026. Se migrará más adelante a .NET 10 (LTS) o superior, por lo que la versión se centraliza en `Directory.Build.props` y `global.json`.

1.3.2 Datos: SQL Server (escritura), MongoDB (modelos de lectura), Redis (caché).

1.3.3 Mensajería: RabbitMQ con MassTransit.

1.3.4 Patrones: Clean Architecture, CQRS con MediatR, eventos de integración, API Gateway, réplicas y balanceo de carga.

1.3.5 Frontends: Angular con SSR y React.

## 1.4 Decisiones tomadas

1.4.1 Monorepo en GitHub. Una solución .NET para el backend, y los frontends en carpetas propias (`web/`).

1.4.2 Multi-tenancy con base de datos compartida y columna `TenantId`, con filtros globales. Evolucionable a una base por tenant.

1.4.3 Entorno local: Docker Compose. Despliegue de pruebas en una VM Ubuntu Server 22.04 (VirtualBox, 8 GB de RAM, 4 CPU, 40 GB de disco), con `git pull` y construcción de imágenes en la propia VM.

1.4.4 CI en GitHub Actions.

1.4.5 Integraciones externas (pasarela de pago, facturación electrónica, correo): fuera de los primeros Specs. Pendiente definir proveedor y país.

## 1.5 Plan de Specs

1.5.1 Spec 0: Fundación y arquitectura (en curso). Ubicación: `.kiro/specs/00-fundacion-arquitectura/`.

1.5.2 Spec 1: Identidad y multi-tenant (usuarios, roles, permisos, JWT).

1.5.3 Spec 2: Catálogo de productos y servicios.

1.5.4 Spec 3: Portal Angular con SEO.

1.5.5 Spec 4: Administración React.

1.5.6 Spec 5: Pedidos y carrito.

1.5.7 Spec 6: Promociones.

1.5.8 Spec 7: Facturación y pagos.

1.5.9 Spec 8: Inventario y reportes.

## 1.6 Estado actual

1.6.1 `requirements.md` del Spec 0: aprobado.

1.6.2 `design.md` del Spec 0: aprobado.

1.6.3 `tasks.md` del Spec 0: aprobado. Grupos 1 a 5 completados y documentados en `docs/`. Los grupos 1 a 3 solo compilan: nada se ha ejecutado contra las bases de datos ni el broker. El grupo 4 (Gateway) se probó en ejecución con un servidor de eco en lugar de `Sample`. El grupo 5 validó la configuración de Compose y construyó las imágenes. El grupo 6 levantó el perfil `core` en la laptop A: la prueba de humo (`infra/scripts/smoke-test.ps1`) pasa 9 de 9, y los datos se verificaron en SQL Server, MongoDB, Redis y RabbitMQ. Se corrigió la serialización de `Guid` en MongoDB (`AddMongo` registra `GuidRepresentation.Standard`). El grupo 7 agregó 25 pruebas automáticas (8 de arquitectura, 3 de regresión de caché, 11 de aislamiento y 3 del flujo CQRS con Testcontainers), todas OK con `dotnet test Sales.sln` (requiere Docker; `--filter "Category=Architecture|Category=Unit"` no lo requiere). La caché usa versión por recurso y tenant (`GetOrCreateVersionedAsync` y `IncrementVersionAsync`), y Redis usa `volatile-lru`: no volver al borrado por prefijo. Siguiente: grupo 8 (CI en GitHub Actions).

1.6.4 Versiones fijadas por licencia y compatibilidad con .NET 9 (ver `Directory.Packages.props`): MediatR 12.5.0, MassTransit 8.5.12, EF Core 9.0.23, OpenTelemetry 1.18.0 (las versiones 1.19 o superiores exigen paquetes Microsoft.Extensions 11), YARP 2.3.0. No subirlas sin revisar licencia y compatibilidad.

1.6.5 Rama de trabajo actual: `feature/specs-sterings-kiro`. Remoto: GitHub `jrodev/sales-prototype-back-v1`.

1.6.6 Herramienta local `dotnet-ef` 9.0.23 en `.config/dotnet-tools.json`. En otra laptop: `dotnet tool restore`. Migraciones: `dotnet tool run dotnet-ef migrations add <Nombre> --project <Infrastructure> --startup-project <Api> --context <DbContext> --output-dir Persistence/Migrations`.

1.6.7 Puertos locales sin Docker: Gateway 5000, `Sample` 5101. En contenedor, todos escuchan en 8080. El Gateway usa el resolver DNS de YARP en Docker y la política `HealthyAndUnknown` (503 si no hay destinos sanos).

1.6.8 Contenedores: `infra/docker-compose.yml` (perfiles `infra`, `core`, `full`), override de desarrollo y `infra/.env` (no versionado; cada laptop crea el suyo desde `.env.example`). Laptop A: `powershell -ExecutionPolicy Bypass -File infra\scripts\deploy.ps1 core`. VM: `bash infra/scripts/deploy.sh full`. Puertos publicados: Gateway 8080, RabbitMQ 15672, observabilidad 18888.

1.6.9 En la laptop A, Docker Desktop 4.97 está instalado por usuario en `%LOCALAPPDATA%\Programs\DockerDesktop\Docker Desktop.exe`. Si `docker info` falla, hay que iniciarlo desde esa ruta.

1.6.10 En Windows PowerShell 5.1, no pasar JSON como argumento a programas externos (`docker exec ... rabbitmqctl`), porque elimina las comillas dobles. Usar la API HTTP del panel de RabbitMQ con `Invoke-RestMethod`. Para reprocesar la cola de errores, ver `docs/06-punto-de-control-local/verificacion-datos.md`, 1.6.

1.6.11 Actualizar esta sección al cambiar el estado de un Spec.
