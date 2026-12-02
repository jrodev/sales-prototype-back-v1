# 1. Docker Compose

## 1.1 Archivos

| Archivo | Uso | Se versiona |
|---|---|---|
| `infra/docker-compose.yml` | Definición base de todos los contenedores. Es lo único que se usa en la VM | Sí |
| `infra/docker-compose.override.yml` | Solo desarrollo: publica los puertos de las bases de datos en `127.0.0.1` | Sí |
| `infra/.env.example` | Plantilla de variables, con contraseñas de ejemplo | Sí |
| `infra/.env` | Variables reales de cada equipo | No (`.gitignore`) |

1.1.1 Compose aplica `docker-compose.override.yml` de forma automática cuando se ejecuta desde `infra/` sin `-f`. En la VM, `deploy.sh` usa `-f docker-compose.yml`, de modo que el archivo de desarrollo no se aplica.

1.1.2 El proyecto de Compose se llama `sales`, y todos los contenedores comparten la red `sales`.

## 1.2 Contenedores

| Servicio | Imagen | Rol | Perfiles |
|---|---|---|---|
| `sqlserver` | `mcr.microsoft.com/mssql/server:2022-latest` | Escritura (comandos) | infra, core, full |
| `mongo` | `mongo:8.0` | Modelos de lectura (consultas) | infra, core, full |
| `redis` | `redis:7.4-alpine` | Caché | infra, core, full |
| `rabbitmq` | `rabbitmq:4.2-management` | Broker de eventos | infra, core, full |
| `observability` | `mcr.microsoft.com/dotnet/aspire-dashboard:13.6` | Logs, trazas y métricas (OTLP) | infra, core, full |
| `sample` | `sales/sample:local` (se construye) | Servicio plantilla | core, full |
| `gateway` | `sales/gateway:local` (se construye) | Punto de entrada | core, full |

1.2.1 Las versiones se pueden cambiar en `.env` (`MSSQL_IMAGE_TAG`, `MONGO_IMAGE_TAG`, etc.) sin editar el Compose.

## 1.3 Perfiles

```mermaid
flowchart TB
    subgraph infra[Perfil infra]
        SQL[(sqlserver)]
        MG[(mongo)]
        RD[(redis)]
        MQ{{rabbitmq}}
        OB[observability]
    end
    subgraph core[Perfil core = infra +]
        GW[gateway]
        S1[sample x1]
    end
    subgraph full[Perfil full = core con]
        S2[sample x2]
    end
```

| Perfil | Contenido | Uso | Memoria de contenedores |
|---|---|---|---|
| `infra` | Solo infraestructura | Ejecutar los servicios .NET desde el IDE contra contenedores | 3584 MB |
| `core` | infra + Gateway + 1 réplica de Sample | Perfil reducido para equipos con pocos recursos (criterio 1.4.11.10) | 4096 MB |
| `full` | core con 2 réplicas de Sample | Probar el balanceo de carga (criterio 1.4.11.6) | 4352 MB |

1.3.1 Compose no permite variar el número de réplicas por perfil. Por eso `sample` usa `replicas: ${SAMPLE_REPLICAS:-1}`, y los scripts fijan `SAMPLE_REPLICAS=2` en el perfil `full`. Si se ejecuta Compose a mano con `--profile full`, hay que fijar la variable o usar `--scale sample=2`.

## 1.4 Orden de arranque

```mermaid
flowchart LR
    SQL[(sqlserver)] -->|healthy| S[sample]
    MG[(mongo)] -->|healthy| S
    RD[(redis)] -->|healthy| S
    MQ{{rabbitmq}} -->|healthy| S
    S -->|started| G[gateway]
```

1.4.1 `sample` espera a que las cuatro dependencias pasen su health check (`condition: service_healthy`). Además, al arrancar reintenta las migraciones hasta 12 veces (grupo 3).

1.4.2 `gateway` solo espera a que `sample` se haya iniciado. No necesita más, porque sus sondeos de `/health/ready` retiran las instancias que todavía no están listas.

## 1.5 Health checks de los contenedores

| Servicio | Comprobación |
|---|---|
| `sqlserver` | `sqlcmd ... -Q 'SELECT 1'` con la contraseña de `sa` |
| `mongo` | `mongosh`: comprueba `rs.status()` y, si el replica set no existe, ejecuta `rs.initiate` |
| `redis` | `redis-cli ping` (la contraseña llega por `REDISCLI_AUTH`) |
| `rabbitmq` | `rabbitmq-diagnostics -q ping` |

1.5.1 Los contenedores .NET no tienen health check de Docker: la imagen `aspnet` no incluye `curl` ni `wget`. Su salud la vigila el Gateway con `/health/ready`.

1.5.2 El replica set de MongoDB se inicializa dentro del health check. Es una técnica común que evita un contenedor o script de inicialización aparte. El primer `rs.initiate` ocurre en el primer sondeo, y desde entonces el check solo lee el estado.

## 1.6 Límites de memoria

| Contenedor | Límite | Ajuste interno |
|---|---|---|
| `sqlserver` | 2048 MB | `MSSQL_MEMORY_LIMIT_MB=1536`, para que SQL Server no choque con el límite del contenedor |
| `mongo` | 512 MB | `--wiredTigerCacheSizeGB 0.25` |
| `redis` | 256 MB | `--maxmemory 200mb` con expulsión `volatile-lru` (solo claves con expiración; desde el grupo 7, para no expulsar los contadores de versión de la caché) |
| `rabbitmq` | 512 MB | RabbitMQ detecta el límite del contenedor |
| `observability` | 256 MB | |
| `gateway` | 256 MB | .NET ajusta el recolector de memoria al límite del contenedor |
| `sample` (por réplica) | 256 MB | Igual que `gateway` |

```mermaid
pie showData title Memoria del perfil full en la VM de 8 GB (MB)
    "sqlserver" : 2048
    "mongo" : 512
    "rabbitmq" : 512
    "redis" : 256
    "observability" : 256
    "gateway" : 256
    "sample x2" : 512
    "Libre para el sistema y servicios futuros" : 3840
```

1.6.1 El total del perfil `full` es 4352 MB, igual al presupuesto del diseño (1.12.2). Quedan unos 3,8 GB para Ubuntu, Docker y la compilación de imágenes en la VM.

## 1.7 Puertos publicados

| Puerto del host | Servicio | VM (`deploy.sh`) | Laptop (con override) |
|---|---|---|---|
| 8080 | Gateway (`GATEWAY_PORT`) | Sí | Sí |
| 15672 | Panel de RabbitMQ | Sí | Sí |
| 18888 | Panel de observabilidad | Sí | Sí |
| 14330 | SQL Server | No | Sí, solo `127.0.0.1` |
| 27017 | MongoDB | No | Sí, solo `127.0.0.1` |
| 6379 | Redis | No | Sí, solo `127.0.0.1` |
| 5672 | RabbitMQ (AMQP) | No | Sí, solo `127.0.0.1` |

1.7.1 `sample` nunca publica puertos: solo se llega a él a través del Gateway (diseño 1.8.7). Es necesario mientras el tenant venga en una cabecera sin firmar.

1.7.2 SQL Server se publica en 14330, no en 1433, para no chocar con una instancia de SQL Server instalada en Windows.

## 1.8 Configuración de los servicios .NET

1.8.1 Los servicios reciben su configuración por variables de entorno, que sustituyen a `appsettings.json` (`__` separa los niveles).

| Variable | Valor en Compose |
|---|---|
| `ConnectionStrings__WriteConnection` | `Server=sqlserver,1433;Database=SalesSample;User Id=sa;Password=...;Encrypt=True;TrustServerCertificate=True` |
| `ConnectionStrings__Mongo` | `mongodb://mongo:27017/?replicaSet=rs0` |
| `ConnectionStrings__Redis` | `redis:6379,password=...,abortConnect=false` |
| `RabbitMq__Host`, `__Username`, `__Password` | `rabbitmq` y las credenciales de `.env` |
| `ApplyMigrationsOnStartup` | `true` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | `http://observability:18889` (gRPC) |
| `Gateway__UseDnsDestinationResolver` | `true` (solo Gateway) |
| `ReverseProxy__Clusters__sample__Destinations__sample__Address` | `http://sample:8080` (solo Gateway) |

1.8.2 `ASPNETCORE_ENVIRONMENT` es `Production` en la VM. El override lo cambia a `Development` para `sample` en la laptop.

## 1.9 Volúmenes

| Volumen | Contenido |
|---|---|
| `sales_sqlserver-data` | Bases de datos de SQL Server |
| `sales_mongo-data` | Datos de MongoDB |
| `sales_rabbitmq-data` | Definiciones y mensajes persistentes de RabbitMQ |

1.9.1 Redis no tiene volumen, porque la caché solo guarda datos reconstruibles.

1.9.2 `deploy.sh down` conserva los volúmenes. Para borrar todos los datos: `docker compose -f docker-compose.yml --profile full down -v` (irreversible).

## 1.10 Riesgos aceptados en el entorno de pruebas

| Riesgo | Motivo | Cuándo se corrige |
|---|---|---|
| Los servicios usan el usuario `sa` de SQL Server | Evita un script de creación de usuarios en esta fase | Antes de producción: un usuario por servicio con permisos mínimos |
| MongoDB sin autenticación | Con replica set, la autenticación exige un archivo de clave compartido | Antes de producción. Mitigación: MongoDB no se publica en la VM y en la laptop solo en `127.0.0.1` |
| `TrustServerCertificate=True` | SQL Server en contenedor usa un certificado autofirmado | En producción, certificado válido |
| Paneles de RabbitMQ y de observabilidad publicados en la VM | Se necesitan para las pruebas | Restringir con el firewall de la VM o no publicarlos |
| Licencia de Redis 7.4 (RSALv2 o SSPL) | Ambas permiten el uso interno | Revisar antes de ofrecer la plataforma como servicio a terceros |
