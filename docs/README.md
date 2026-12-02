# 1. Documentación técnica de Sales Platform

## 1.1 Propósito

1.1.1 Esta carpeta documenta, paso a paso, lo que se construye en la plataforma de ventas de productos y servicios (B2B y B2C, multi-tenant). Cada grupo de tareas del Spec 0 tiene su propia subcarpeta con el detalle de lo que se hizo, por qué, y cómo se verificó.

1.1.2 Cada documento existe en dos formatos que se mantienen juntos: un archivo `.md` (fuente, versionado y editable) y un archivo `.html` con diseño (generado a partir del `.md`).

## 1.2 Organización

1.2.1 Cada subcarpeta corresponde a un grupo de tareas de `.kiro/specs/00-fundacion-arquitectura/tasks.md`.

| Carpeta | Contenido | Estado |
|---|---|---|
| [00-planificacion](00-planificacion/README.md) | Requisitos, diseño, plan de tareas y decisiones tomadas | Completado |
| [01-repositorio-base](01-repositorio-base/README.md) | Solución .NET, configuración central y estructura de carpetas | Completado |
| [02-building-blocks](02-building-blocks/README.md) | Componentes técnicos compartidos por los microservicios | Completado (compila; sin pruebas de ejecución) |
| [03-servicio-sample](03-servicio-sample/README.md) | Servicio plantilla con el flujo CQRS completo | Completado (compila y genera la migración; sin ejecutar) |
| [04-api-gateway](04-api-gateway/README.md) | Gateway con YARP y balanceo de carga | Completado (probado en ejecución con un servidor de eco; el balanceo entre réplicas queda para el grupo 10) |
| [05-infraestructura-contenedores](05-infraestructura-contenedores/README.md) | Dockerfiles, Docker Compose y scripts de despliegue | Completado (configuración validada e imágenes construidas; los contenedores se levantan en el grupo 6) |
| [06-punto-de-control-local](06-punto-de-control-local/README.md) | Verificación del flujo completo en la laptop con Docker Desktop | Completado (probado en ejecución: 9 de 9 pruebas OK y datos verificados en cada almacén) |
| [07-pruebas](07-pruebas/README.md) | Pruebas de arquitectura, aislamiento de tenant, flujo CQRS y corrección de la caché | Completado (25 de 25 pruebas automáticas OK) |
| 08-integracion-continua | Pipeline de GitHub Actions | Pendiente |
| 09-documentacion-despliegue | README raíz y guía de despliegue en la VM Ubuntu | Pendiente |
| 10-punto-de-control-final | Despliegue en la VM y CI en verde | Pendiente |

1.2.2 Las carpetas pendientes se crean cuando se ejecuta su grupo.

## 1.3 Convención de numeración

1.3.1 Todo título, subtítulo, párrafo y subpárrafo lleva un número jerárquico (por ejemplo, 2.3.1), para poder referenciarlo en comentarios, revisiones y tareas.

1.3.2 La numeración reinicia en cada archivo. Para referirse a un punto de otro archivo se cita el archivo y el número, por ejemplo: "`02-building-blocks/application.md`, 2.3.1".

## 1.4 Cómo generar el HTML

1.4.1 Requisito: Node.js instalado. El generador está en `tools/docs/` y usa solo la librería `marked`.

1.4.2 Primera vez, desde `tools/docs`:

```powershell
npm.cmd install
```

1.4.3 Cada vez que se cambie algún `.md`:

```powershell
npm.cmd run build
```

1.4.4 En Linux o macOS se usa `npm install` y `npm run build`. En Windows se usa `npm.cmd` porque la política de ejecución de PowerShell puede bloquear `npm.ps1`.

1.4.5 El comando recorre todos los `.md` de `docs/`, y genera un `.html` junto a cada uno. `README.md` se convierte en `index.html` de su carpeta, y los enlaces entre archivos `.md` se reescriben a `.html`.

1.4.6 Los diagramas Mermaid se dibujan en el navegador y necesitan conexión a internet. Sin conexión se muestra el código del diagrama.

## 1.5 Regla de documentación continua

1.5.1 Al terminar cada grupo de tareas se crea o actualiza su subcarpeta con documentos `.md`, se genera el HTML y se actualiza la tabla de la sección 1.2.

1.5.2 Esta regla también figura en `.kiro/steering/proyecto.md`, para que cualquier sesión de Kiro, en cualquier laptop, la aplique.

## 1.6 Documentos de planificación fuera de esta carpeta

1.6.1 Los documentos del Spec viven en `.kiro/specs/00-fundacion-arquitectura/`: `requirements.md`, `design.md` y `tasks.md`.

1.6.2 El contexto del proyecto para Kiro está en `.kiro/steering/proyecto.md`.
