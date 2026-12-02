# 1. Grupo 1: repositorio y solución base

## 1.1 Objetivo

1.1.1 Dejar listo el esqueleto del monorepo: la solución .NET, la configuración común de todos los proyectos y la estructura de carpetas. Cumple los requisitos 1.4.1.1, 1.4.1.4, 1.4.1.6, 1.4.1.7 y 1.4.1.9 del Spec 0.

## 1.2 Tareas realizadas

| Tarea | Descripción | Estado |
|---|---|---|
| 1.1 | Crear `.gitignore`, `.editorconfig` y `Sales.sln` | Completada |
| 1.2 | Crear `Directory.Build.props`, `global.json` y `Directory.Packages.props` | Completada |
| 1.3 | Crear la estructura de carpetas | Completada |

## 1.3 Punto de partida

1.3.1 El workspace contenía solo la carpeta `.git`, con el remoto `origin` apuntando a `github.com/jrodev/sales-prototype-back-v1`. La rama de trabajo es `feature/specs-sterings-kiro`.

1.3.2 El SDK instalado es .NET 9.0.321.

## 1.4 Archivos de la raíz

| Archivo | Para qué sirve |
|---|---|
| `Sales.sln` | Solución .NET del backend. Reúne todos los proyectos de `src/` y `tests/` |
| `.gitignore` | Archivos que Git ignora |
| `.editorconfig` | Reglas de estilo de código para todos los editores |
| `global.json` | Fija la versión del SDK de .NET |
| `Directory.Build.props` | Configuración común de todos los proyectos |
| `Directory.Packages.props` | Versiones de todos los paquetes NuGet |

1.4.1 El detalle de los tres archivos de configuración está en [configuración central](configuracion-central.md).

## 1.5 Reglas añadidas al `.gitignore`

1.5.1 Sobre la plantilla de `dotnet new gitignore` se agregaron estas reglas:

| Regla | Motivo |
|---|---|
| `node_modules/` | Dependencias de los frontends y de las herramientas |
| `/web/**/dist/` y `/web/**/.angular/` | Resultados de compilar Angular y React |
| `.env` y `.env.*` | Variables de entorno reales, con contraseñas |
| `!.env.example` | Excepción: la plantilla sí se versiona |
| `/infra/data/` | Datos locales de los contenedores |

## 1.6 Estructura de carpetas

```text
/
├── .github/workflows/     Pipeline de CI (grupo 8)
├── .kiro/                 Specs y steering de Kiro
├── docs/                  Esta documentación
├── infra/scripts/         Docker Compose y scripts (grupo 5)
├── src/
│   ├── BuildingBlocks/    Componentes compartidos (grupo 2)
│   ├── Gateway/           API Gateway (grupo 4)
│   └── Services/          Microservicios (grupo 3 en adelante)
├── tests/                 Pruebas (grupo 7)
├── web/                   Portal Angular y administración React
├── tools/docs/            Generador de la documentación HTML
├── Directory.Build.props
├── Directory.Packages.props
├── global.json
└── Sales.sln
```

1.6.1 Las carpetas vacías tienen un archivo `.gitkeep`, porque Git no versiona carpetas sin archivos. Se pueden borrar cuando la carpeta tenga contenido real.

## 1.7 Verificación

1.7.1 `dotnet build Sales.sln` resolvió el SDK 9.0.321 a través de `global.json`. En ese momento no había proyectos, y el comando solo avisó que no había nada que restaurar, como se esperaba.

## 1.8 Estado de Git

1.8.1 Los archivos de este grupo se crearon sin hacer commit. La confirmación y el `push` los realiza el usuario, o se le pide a Kiro.

## 1.9 Cómo se aplica en el resto del proyecto

1.9.1 Todo proyecto nuevo se crea con un `.csproj` mínimo, sin `TargetFramework` ni versiones de paquetes, porque ambos vienen de los archivos de la raíz.

1.9.2 Para migrar a otra versión de .NET basta con cambiar tres puntos, descritos en [configuración central](configuracion-central.md), sección 1.5.
