# 1. Imágenes de los servicios .NET

## 1.1 Archivos

| Archivo | Imagen |
|---|---|
| `src/Services/Sample/Sales.Sample.Api/Dockerfile` | `sales/sample` |
| `src/Gateway/Sales.Gateway/Dockerfile` | `sales/gateway` |
| `.dockerignore` (raíz) | Excluye lo que no hace falta para compilar |

1.1.1 El contexto de construcción es la raíz del repositorio, porque los proyectos necesitan `global.json`, `Directory.Build.props`, `Directory.Packages.props` y los BuildingBlocks.

## 1.2 Etapas

```mermaid
flowchart LR
    subgraph build[Etapa build: sdk 9.0]
        A[Copiar props y .csproj] --> B[dotnet restore]
        B --> C[Copiar código]
        C --> D[dotnet publish -c Release]
    end
    subgraph final[Etapa final: aspnet 9.0]
        E[Copiar /app/publish] --> F[USER app sin privilegios]
        F --> G[dotnet Sales.*.dll en :8080]
    end
    D --> E
```

| Etapa | Imagen base | Qué hace |
|---|---|---|
| `build` | `mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION}` | Restaura y publica en modo Release |
| `final` | `mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION}` | Solo el runtime y la aplicación publicada |

1.2.1 La imagen final no contiene el SDK ni el código fuente.

## 1.3 Caché de capas

1.3.1 Primero se copian solo los archivos de configuración y los `.csproj`, y se ejecuta `dotnet restore`. Luego se copia el código. Así, un cambio de código no vuelve a descargar los paquetes NuGet: Docker reutiliza la capa del `restore` mientras los `.csproj` no cambien.

1.3.2 Al agregar un proyecto nuevo a un servicio, hay que añadir su línea `COPY .../*.csproj` en el Dockerfile.

## 1.4 Versión de .NET

1.4.1 Ambos Dockerfiles empiezan con `ARG DOTNET_VERSION=9.0`. Compose pasa el valor de `DOTNET_VERSION` del `.env`. Para migrar a .NET 10 se cambia ese valor (además de `Directory.Build.props` y `global.json`), sin editar los Dockerfiles (criterio 1.4.1.8).

## 1.5 Seguridad

| Medida | Detalle |
|---|---|
| Usuario sin privilegios | `USER $APP_UID`: usuario `app` que traen las imágenes oficiales de .NET |
| Puerto no privilegiado | 8080 (`ASPNETCORE_HTTP_PORTS`) |
| Sin secretos en la imagen | Las contraseñas llegan por variables de entorno en tiempo de ejecución |
| `.dockerignore` | Excluye `.env`, `.git`, `.kiro`, `docs`, `bin` y `obj` del contexto |

## 1.6 Plataforma

1.6.1 Las imágenes se construyen para `linux/amd64` (`platform` en Compose). La laptop, la VM y la imagen de SQL Server son x64. SQL Server no publica imagen ARM, así que un equipo ARM no podría ejecutar el perfil completo de forma nativa.

## 1.7 Construcción manual

```powershell
docker build -f src/Services/Sample/Sales.Sample.Api/Dockerfile -t sales/sample:local .
docker build -f src/Gateway/Sales.Gateway/Dockerfile -t sales/gateway:local .
```

1.7.1 Normalmente no hace falta: `deploy.sh` y `deploy.ps1` usan `up --build`.
