# Imagen del API Gateway. Contexto de construcción: la raíz del repositorio.
#   docker build -f src/Gateway/Sales.Gateway/Dockerfile -t sales/gateway .
ARG DOTNET_VERSION=9.0

# ---- Etapa 1: compilación ----
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/BuildingBlocks/Sales.BuildingBlocks.Domain/*.csproj src/BuildingBlocks/Sales.BuildingBlocks.Domain/
COPY src/BuildingBlocks/Sales.BuildingBlocks.Application/*.csproj src/BuildingBlocks/Sales.BuildingBlocks.Application/
COPY src/BuildingBlocks/Sales.BuildingBlocks.Web/*.csproj src/BuildingBlocks/Sales.BuildingBlocks.Web/
COPY src/Gateway/Sales.Gateway/*.csproj src/Gateway/Sales.Gateway/
RUN dotnet restore src/Gateway/Sales.Gateway/Sales.Gateway.csproj

COPY src/BuildingBlocks/Sales.BuildingBlocks.Domain/ src/BuildingBlocks/Sales.BuildingBlocks.Domain/
COPY src/BuildingBlocks/Sales.BuildingBlocks.Application/ src/BuildingBlocks/Sales.BuildingBlocks.Application/
COPY src/BuildingBlocks/Sales.BuildingBlocks.Web/ src/BuildingBlocks/Sales.BuildingBlocks.Web/
COPY src/Gateway/Sales.Gateway/ src/Gateway/Sales.Gateway/
RUN dotnet publish src/Gateway/Sales.Gateway/Sales.Gateway.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- Etapa 2: ejecución ----
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final
WORKDIR /app
COPY --from=build /app/publish .

USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Sales.Gateway.dll"]
