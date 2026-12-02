# 1. Configuración central de la solución

## 1.1 Idea general

1.1.1 La configuración que es igual para todos los proyectos vive una sola vez en la raíz. Así, un proyecto nuevo es un `.csproj` casi vacío, y los cambios globales (como migrar de versión de .NET) se hacen en un único lugar.

## 1.2 `Directory.Build.props`

1.2.1 MSBuild lo lee automáticamente para todos los proyectos que estén debajo de él.

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisLevel>latest</AnalysisLevel>
    <EnforceCodeStyleInBuild>false</EnforceCodeStyleInBuild>
    <GenerateDocumentationFile>false</GenerateDocumentationFile>
    <RootNamespace>$(MSBuildProjectName)</RootNamespace>
  </PropertyGroup>
</Project>
```

1.2.2 Qué hace cada propiedad:

| Propiedad | Efecto |
|---|---|
| `TargetFramework` | Versión de .NET de todos los proyectos (`net9.0`) |
| `Nullable` | Activa el análisis de referencias nulas |
| `ImplicitUsings` | Incluye automáticamente los `using` comunes |
| `TreatWarningsAsErrors` | Una advertencia rompe la compilación, para no acumular deuda |
| `AnalysisLevel` | Usa el nivel más reciente de los analizadores de código |
| `RootNamespace` | El espacio de nombres raíz coincide con el nombre del proyecto |

## 1.3 `global.json`

```json
{
  "sdk": {
    "version": "9.0.100",
    "rollForward": "latestFeature",
    "allowPrerelease": false
  }
}
```

1.3.1 Fija la versión del SDK que usan el equipo y el CI.

1.3.2 `rollForward: latestFeature` permite usar un SDK 9.0.x de una banda de características posterior, como el 9.0.321 instalado. No acepta versiones mayores (10.x) ni preliminares.

## 1.4 `Directory.Packages.props`

1.4.1 Activa la gestión central de paquetes (`ManagePackageVersionsCentrally`) y la fijación transitiva (`CentralPackageTransitivePinningEnabled`).

1.4.2 En los `.csproj` los paquetes se referencian sin versión:

```xml
<PackageReference Include="MediatR" />
```

1.4.3 La versión se define aquí, una sola vez:

```xml
<PackageVersion Include="MediatR" Version="12.5.0" />
```

1.4.4 La fijación transitiva impide que una dependencia indirecta traiga una versión distinta de la elegida. Si una dependencia exige una versión superior, la restauración falla con el error NU1109. Esto ocurrió con OpenTelemetry (ver [paquetes y licencias](../02-building-blocks/paquetes-y-licencias.md)) y es un comportamiento deseado: evita mezclar versiones sin darse cuenta.

## 1.5 Cómo migrar a otra versión de .NET

1.5.1 Pasos mínimos, por ejemplo, de .NET 9 a .NET 10:

1. Instalar el SDK nuevo en cada equipo.
2. Cambiar `TargetFramework` en `Directory.Build.props`.
3. Cambiar `sdk.version` en `global.json`.
4. Subir las versiones de los paquetes que dependen de la plataforma (EF Core, Microsoft.Extensions.\*, ASP.NET Core) en `Directory.Packages.props`.
5. Cambiar `DOTNET_VERSION` en el archivo `.env` de los contenedores (disponible desde el grupo 5).
6. Compilar, ejecutar las pruebas y revisar las notas de cambios incompatibles de la versión nueva.

1.5.2 El procedimiento completo se documentará en la tarea 9.3.

## 1.6 Paquetes definidos hasta ahora

1.6.1 La lista completa, con versiones y motivo, está en [paquetes y licencias](../02-building-blocks/paquetes-y-licencias.md).
