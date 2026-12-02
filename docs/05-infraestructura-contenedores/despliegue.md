# 1. Scripts de despliegue y configuración

## 1.1 Dos scripts, dos entornos

| Script | Entorno | Archivos de Compose | Puertos de bases de datos |
|---|---|---|---|
| `infra/scripts/deploy.sh` | VM Ubuntu 22.04 (laptop B) | Solo `docker-compose.yml` | No se publican |
| `infra/scripts/deploy.ps1` | Laptop con Docker Desktop (laptop A) | `docker-compose.yml` + `docker-compose.override.yml` | Publicados en `127.0.0.1` |

```mermaid
flowchart LR
    GH[(GitHub)] -->|git pull| A[Laptop A: Windows + Docker Desktop]
    GH -->|git pull| B[Laptop B: VM Ubuntu en VirtualBox]
    A -->|deploy.ps1 core| DA[Contenedores de desarrollo]
    B -->|deploy.sh full| DB[Contenedores de prueba]
```

1.1.1 Las dos laptops construyen sus propias imágenes a partir del mismo código. No se usa un registro de imágenes (criterio 1.4.11.7).

## 1.2 Acciones

| Acción | Qué hace |
|---|---|
| `infra` | Levanta solo la infraestructura |
| `core` | Infraestructura, Gateway y 1 réplica de Sample |
| `full` | Igual que `core`, con 2 réplicas de Sample |
| `status` | Muestra el estado de los contenedores |
| `logs [servicio]` | Sigue los logs (todos o de un servicio) |
| `down` | Detiene y elimina los contenedores. Conserva los datos |

1.2.1 `infra`, `core` y `full` ejecutan `docker compose up -d --build --remove-orphans`: construyen las imágenes que cambiaron y eliminan los contenedores que ya no pertenecen al perfil.

## 1.3 Verificaciones antes de desplegar

| Verificación | `deploy.sh` (VM) | `deploy.ps1` (laptop) |
|---|---|---|
| Docker instalado y en ejecución | Error si falta | Error si falta |
| Existe `infra/.env` | Error si falta | Error si falta |
| Contraseñas de ejemplo (`Cambiar...`) | **Error**: no despliega | Aviso: se acepta en desarrollo |
| Memoria | Error si la RAM total no alcanza; aviso si la disponible es baja | Error si la memoria asignada a Docker Desktop no alcanza |

1.3.1 Memoria necesaria por perfil (contenedores más 1024 MB para el sistema):

| Perfil | Contenedores | Necesaria |
|---|---|---|
| `infra` | 3584 MB | 4608 MB |
| `core` | 4096 MB | 5120 MB |
| `full` | 4352 MB | 5376 MB |

1.3.2 En Windows, la memoria de Docker Desktop la define WSL2 y no es la RAM total de la laptop. Si no alcanza, se ajusta en `%UserProfile%\.wslconfig` (por ejemplo, `memory=8GB`) y se reinicia WSL con `wsl --shutdown`.

## 1.4 Primer uso en la laptop con Docker Desktop

```powershell
# 1. Crear la configuración local (una sola vez)
Copy-Item infra\.env.example infra\.env
# 2. Editar infra\.env y cambiar las contraseñas
# 3. Levantar el perfil reducido
powershell -ExecutionPolicy Bypass -File infra\scripts\deploy.ps1 core
```

1.4.1 Se usa `-ExecutionPolicy Bypass` porque en esta laptop la política de PowerShell bloquea los scripts `.ps1`. Solo afecta a esa ejecución.

## 1.5 Primer uso en la VM Ubuntu

```bash
git pull
cp infra/.env.example infra/.env
nano infra/.env                 # cambiar las contraseñas
bash infra/scripts/deploy.sh full
```

1.5.1 Se usa `bash infra/scripts/deploy.sh` para no depender del permiso de ejecución del archivo. Para ejecutarlo directamente: `chmod +x infra/scripts/deploy.sh` (o, antes del commit, `git add --chmod=+x infra/scripts/deploy.sh`).

1.5.2 `.gitattributes` obliga a que los `.sh` tengan finales de línea LF. Con CRLF, bash falla en Linux con el error `bad interpreter`.

1.5.3 La guía completa de la VM (instalación de Docker en Ubuntu 22.04 y red de VirtualBox) es la tarea 9.2.

## 1.6 Actualizar una instalación

```bash
git pull
bash infra/scripts/deploy.sh full
```

1.6.1 Compose reconstruye solo las imágenes cuyo código cambió y recrea solo los contenedores afectados. Las migraciones nuevas se aplican al arrancar `sample`.

## 1.7 Variables de `.env`

| Grupo | Variables | Notas |
|---|---|---|
| Versión de .NET | `DOTNET_VERSION` | `9.0`. Se cambia al migrar |
| Imágenes propias | `IMAGE_TAG` | `local` |
| Entorno | `ASPNETCORE_ENVIRONMENT` | `Production` |
| Réplicas | `SAMPLE_REPLICAS` | Los scripts la fijan según el perfil |
| Credenciales | `MSSQL_SA_PASSWORD`, `REDIS_PASSWORD`, `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | Obligatorias. Compose se niega a arrancar si faltan |
| Puertos publicados | `GATEWAY_PORT`, `RABBITMQ_UI_PORT`, `OBSERVABILITY_UI_PORT` | 8080, 15672 y 18888 |
| Puertos de desarrollo | `SQLSERVER_PORT`, `MONGO_PORT`, `REDIS_PORT`, `RABBITMQ_AMQP_PORT` | Solo los usa el override |
| Versiones de infraestructura | `MSSQL_IMAGE_TAG`, `MONGO_IMAGE_TAG`, `REDIS_IMAGE_TAG`, `RABBITMQ_IMAGE_TAG`, `ASPIRE_DASHBOARD_TAG` | |

1.7.1 Reglas de las contraseñas: SQL Server exige al menos 8 caracteres con mayúsculas, minúsculas, números y símbolos. No deben contener `;` ni comillas, porque se insertan en cadenas de conexión.

1.7.2 En esta laptop se creó `infra/.env` con contraseñas aleatorias de 24 caracteres. El archivo no se sube a Git (`git check-ignore` lo confirma). La otra laptop debe crear el suyo.

## 1.8 Direcciones una vez desplegado

| Recurso | Dirección |
|---|---|
| API (a través del Gateway) | `http://<host>:8080/api/sample/items` |
| Panel de RabbitMQ | `http://<host>:15672` (usuario y clave de `.env`) |
| Panel de observabilidad | `http://<host>:18888` |

1.8.1 `<host>` es `localhost` en la laptop, o la IP de la VM vista desde Windows.

1.8.2 El panel de observabilidad pide un token de acceso la primera vez. Se obtiene con `deploy.sh logs observability` (o `deploy.ps1 logs observability`), en la línea que contiene `login?t=`.
