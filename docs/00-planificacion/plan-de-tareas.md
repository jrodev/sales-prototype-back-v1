# 1. Plan de tareas del Spec 0

## 1.1 Fuente

1.1.1 La lista completa, con los requisitos y las secciones del diseño de cada tarea, está en `.kiro/specs/00-fundacion-arquitectura/tasks.md`. Este documento resume el estado.

## 1.2 Grupos de tareas

| Grupo | Contenido | Estado | Documentación |
|---|---|---|---|
| 1 | Repositorio y solución base | Completado | [01-repositorio-base](../01-repositorio-base/README.md) |
| 2 | Componentes compartidos (BuildingBlocks) | Completado (sin pruebas de ejecución) | [02-building-blocks](../02-building-blocks/README.md) |
| 3 | Servicio plantilla `Sample` | Completado (sin ejecutar) | [03-servicio-sample](../03-servicio-sample/README.md) |
| 4 | API Gateway (YARP) | Completado (probado con un servidor de eco) | [04-api-gateway](../04-api-gateway/README.md) |
| 5 | Infraestructura y contenedores | Completado (configuración validada e imágenes construidas; contenedores sin levantar) | [05-infraestructura-contenedores](../05-infraestructura-contenedores/README.md) |
| 6 | Punto de control: ejecución local | Completado (9 de 9 pruebas OK en ejecución) | [06-punto-de-control-local](../06-punto-de-control-local/README.md) |
| 7 | Pruebas exigidas por los requisitos | Completado (25 de 25 pruebas OK; incluye la corrección de la caché) | [07-pruebas](../07-pruebas/README.md) |
| 8 | Integración continua | Pendiente | |
| 9 | Documentación y despliegue de pruebas | Pendiente | |
| 10 | Punto de control final | Pendiente | |

## 1.3 Orden y dependencias

```mermaid
flowchart LR
    G1[1 Repositorio base] --> G2[2 BuildingBlocks]
    G2 --> G3[3 Servicio Sample]
    G3 --> G4[4 API Gateway]
    G3 --> G5[5 Contenedores]
    G4 --> G5
    G5 --> G6[6 Control local]
    G6 --> G7[7 Pruebas]
    G7 --> G8[8 CI]
    G8 --> G9[9 Documentación y VM]
    G9 --> G10[10 Control final]
```

## 1.4 Puntos de control

1.4.1 **Grupo 6:** el flujo completo se verifica a mano en la laptop con Docker Desktop. Si hay dudas o fallos, se consulta al usuario antes de seguir.

1.4.2 **Grupo 10:** despliegue del perfil `full` en la VM Ubuntu y comprobación del balanceo entre dos réplicas. También se confirma que el CI de GitHub pasa en verde.

## 1.5 Regla de trabajo

1.5.1 Se ejecuta un grupo a la vez. Al terminar se revisa con el usuario, se marca en `tasks.md`, se actualiza la sección 1.6 del steering y se documenta en `docs/`.
