# 1. Grupo 5: infraestructura y contenedores

## 1.1 Objetivo

1.1.1 Que toda la plataforma (bases de datos, broker, observabilidad, Gateway y servicios) se levante con un solo comando, igual en la laptop con Docker Desktop y en la VM Ubuntu, y que quepa en los 8 GB de la VM.

1.1.2 Cumple los requisitos 1.4.9 (entorno local reproducible) y la parte de contenedores del 1.4.11 (despliegue en Linux), además del criterio 1.4.1.8 (versión de .NET parametrizada).

## 1.2 Tareas realizadas

| Tarea | Descripción | Estado |
|---|---|---|
| 5.1 | Dockerfiles de varias etapas para `Sample` y `Gateway`, con `ARG DOTNET_VERSION` y usuario sin privilegios | Completada |
| 5.2 | `docker-compose.yml` con SQL Server, MongoDB (replica set `rs0`), Redis, RabbitMQ y Aspire Dashboard, con límites de memoria | Completada |
| 5.3 | Servicios `gateway` y `sample` con los perfiles `infra`, `core` y `full` | Completada |
| 5.4 | `docker-compose.override.yml` y `.env.example` | Completada |
| 5.5 | `deploy.sh` (con verificación de memoria) y `deploy.ps1` | Completada |

## 1.3 Vista general

```mermaid
flowchart LR
    U[Cliente / navegador] -->|:8080| GW[gateway]
    U -->|:15672| MQUI[Panel RabbitMQ]
    U -->|:18888| OBS[Panel observabilidad]
    subgraph red[Red Docker 'sales']
        GW --> S1[sample]
        GW --> S2[sample réplica 2]
        S1 --> SQL[(sqlserver)]
        S1 --> MG[(mongo rs0)]
        S1 --> RD[(redis)]
        S1 <--> MQ{{rabbitmq}}
        S1 -. OTLP .-> OBS
        GW -. OTLP .-> OBS
        MQUI --- MQ
    end
```

1.3.1 Solo el Gateway y los dos paneles quedan accesibles desde fuera de la red de Docker. Los servicios y las bases de datos no publican puertos en la VM.

## 1.4 Archivos creados

| Archivo | Contenido | Documento |
|---|---|---|
| `src/Services/Sample/Sales.Sample.Api/Dockerfile` | Imagen de `sample` | [imágenes](imagenes.md) |
| `src/Gateway/Sales.Gateway/Dockerfile` | Imagen de `gateway` | [imágenes](imagenes.md) |
| `.dockerignore` | Exclusiones del contexto de construcción | [imágenes](imagenes.md) |
| `infra/docker-compose.yml` | Contenedores, perfiles, límites y health checks | [Docker Compose](docker-compose.md) |
| `infra/docker-compose.override.yml` | Puertos de desarrollo en `127.0.0.1` | [Docker Compose](docker-compose.md) |
| `infra/.env.example` | Plantilla de variables | [despliegue](despliegue.md) |
| `infra/scripts/deploy.sh` | Despliegue en la VM | [despliegue](despliegue.md) |
| `infra/scripts/deploy.ps1` | Despliegue en la laptop | [despliegue](despliegue.md) |
| `.gitattributes` | LF obligatorio para los `.sh` | [despliegue](despliegue.md) |

1.4.1 También se creó `infra/.env` en esta laptop, con contraseñas aleatorias. No se sube a Git.

## 1.5 Versiones de las imágenes de infraestructura

| Imagen | Versión prevista en el diseño | Versión elegida | Motivo del cambio |
|---|---|---|---|
| SQL Server | 2022 | `2022-latest` | |
| MongoDB | (sin fijar) | `8.0` | Versión estable actual |
| Redis | (sin fijar) | `7.4-alpine` | Imagen ligera |
| RabbitMQ | 3.x | `4.2-management` | La línea 3.13 ya no recibe soporte de la comunidad |
| Aspire Dashboard | 9.0 | `13.6` | Versión vigente. Es una herramienta independiente: recibe OTLP de cualquier versión de .NET |

1.5.1 Las etiquetas se consultaron en los registros de MCR y Docker Hub durante este grupo. RabbitMQ 4.2 con MassTransit 8.5 y Aspire Dashboard 13.6 se comprueban en ejecución en el grupo 6.

## 1.6 Verificación realizada

| N.º | Verificación | Resultado |
|---|---|---|
| V1 | `docker compose config` del perfil `infra` | Válido: 5 servicios |
| V2 | `docker compose config` del perfil `core` | Válido: 7 servicios |
| V3 | `docker compose config` del perfil `full` con `SAMPLE_REPLICAS=2` | Válido: `sample` con 2 réplicas |
| V4 | Puertos publicados sin override (VM) | Solo 8080, 15672 y 18888 |
| V5 | Puertos con override (laptop) | Además, SQL Server, MongoDB, Redis y AMQP, todos en `127.0.0.1` |
| V6 | Límites de memoria efectivos | Coinciden con la tabla de [Docker Compose](docker-compose.md), 1.6 |
| V7 | Sintaxis de `deploy.sh` (`bash -n` con Git Bash) | Sin errores |
| V8 | `infra/.env` ignorado por Git | Confirmado con `git check-ignore` |
| V9 | Construcción de las imágenes (`docker compose --profile core build`) | Correcta en 129 s, incluida la descarga de las imágenes base: `sales/sample:local` 381 MB y `sales/gateway:local` 365 MB |
| V10 | Usuario y puerto de las imágenes | Ambas se ejecutan como `uid=1654(app)` (no root) y exponen `8080/tcp` |

1.6.1 Entorno de la verificación: Docker Desktop 4.97.0 y Docker Compose v5.6.1 en la laptop A, con 16 CPU y 7804 MB asignados a Docker. Esa memoria alcanza para los perfiles `core` (5120 MB) y `full` (5376 MB).

```mermaid
xychart-beta
    title "Memoria necesaria por perfil frente a la disponible (MB)"
    x-axis ["infra", "core", "full", "Docker en laptop A", "VM de pruebas"]
    y-axis "MB" 0 --> 8500
    bar [4608, 5120, 5376, 7804, 8192]
```

## 1.7 Qué NO se ha verificado

1.7.1 Levantar los contenedores y el flujo completo. Es el objetivo del grupo 6 (punto de control local).

1.7.2 `deploy.sh` en Ubuntu. Solo se comprobó su sintaxis. Se ejecuta en la VM en el grupo 10.

1.7.3 `deploy.ps1` se ejecutará en el grupo 6.

## 1.8 Problemas encontrados y cómo se resolvieron

| Problema | Causa | Solución |
|---|---|---|
| Docker no respondía | Docker Desktop estaba detenido, y no está en la ruta habitual: se instaló por usuario en `AppData\Local\Programs\DockerDesktop` | Se localizó con el registro de Windows y se inició desde esa ruta |
| Error al generar contraseñas | Windows PowerShell 5.1 no tiene `RandomNumberGenerator.GetInt32` | Se usó `RNGCryptoServiceProvider` |
| Variable `$profile` en `deploy.ps1` | Coincide con la variable automática `$PROFILE` de PowerShell | Se renombró a `$composeProfile` |

## 1.9 Documentos de este grupo

1.9.1 [Imágenes](imagenes.md), [Docker Compose](docker-compose.md) y [Scripts de despliegue y configuración](despliegue.md).
