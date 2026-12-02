# Imagen del servicio Sample. Contexto de construcción: la raíz del repositorio.
#   docker build -f src/Services/Sample/Sales.Sample.Api/Dockerfile -t sales/sample .
# La versión de .NET llega como argumento (DOTNET_VERSION en infra/.env).
ARG DOTNET_VERSION=9.0

# ---- Etapa 1: compilación ----
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src

# Primero solo la configuración central y los .csproj, para reutilizar la caché de "restore".
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/BuildingBlocks/Sales.BuildingBlocks.Domain/*.csproj src/BuildingBlocks/Sales.BuildingBlocks.Domain/
COPY src/BuildingBlocks/Sales.BuildingBlocks.Application/*.csproj src/BuildingBlocks/Sales.BuildingBlocks.Application/
COPY src/BuildingBlocks/Sales.BuildingBlocks.Infrastructure/*.csproj src/BuildingBlocks/Sales.BuildingBlocks.Infrastructure/
COPY src/BuildingBlocks/Sales.BuildingBlocks.Web/*.csproj src/BuildingBlocks/Sales.BuildingBlocks.Web/
COPY src/Services/Sample/Sales.Sample.Domain/*.csproj src/Services/Sample/Sales.Sample.Domain/
COPY src/Services/Sample/Sales.Sample.Contracts/*.csproj src/Services/Sample/Sales.Sample.Contracts/
COPY src/Services/Sample/Sales.Sample.Application/*.csproj src/Services/Sample/Sales.Sample.Application/
COPY src/Services/Sample/Sales.Sample.Infrastructure/*.csproj src/Services/Sample/Sales.Sample.Infrastructure/
COPY src/Services/Sample/Sales.Sample.Api/*.csproj src/Services/Sample/Sales.Sample.Api/
RUN dotnet restore src/Services/Sample/Sales.Sample.Api/Sales.Sample.Api.csproj

# Después el código fuente.
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Sample/ src/Services/Sample/
RUN dotnet publish src/Services/Sample/Sales.Sample.Api/Sales.Sample.Api.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- Etapa 2: ejecución ----
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final
WORKDIR /app
COPY --from=build /app/publish .

# Usuario sin privilegios que ya incluyen las imágenes oficiales de .NET.
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Sales.Sample.Api.dll"]
