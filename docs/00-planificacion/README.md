# 1. Grupo 0: planificación y especificación del Spec 0

## 1.1 Resumen

1.1.1 Antes de escribir código se definió el Spec 0 (fundación y arquitectura inicial) en tres documentos: requisitos, diseño y tareas. Los tres se revisaron y aprobaron por el usuario antes de pasar al siguiente.

1.1.2 Este grupo no tiene código. Su resultado es el acuerdo sobre qué construir, con qué tecnologías y en qué orden.

## 1.2 Entregables

| Archivo | Contenido | Estado |
|---|---|---|
| `.kiro/specs/00-fundacion-arquitectura/requirements.md` | 11 requisitos con criterios de aceptación numerados | Aprobado |
| `.kiro/specs/00-fundacion-arquitectura/design.md` | Arquitectura, estructura del monorepo, flujos, multi-tenancy, despliegue y riesgos | Aprobado |
| `.kiro/specs/00-fundacion-arquitectura/tasks.md` | 10 grupos de tareas trazables a los requisitos y al diseño | Aprobado |
| `.kiro/steering/proyecto.md` | Contexto del proyecto y preferencias, para persistirlos entre sesiones y laptops | Creado |

## 1.3 Alcance del proyecto

1.3.1 Plataforma de ventas de productos y servicios, B2B y B2C, para varias empresas (multi-tenant).

1.3.2 Solución completa:
- 1.3.2.1 Backend con arquitectura de microservicios en .NET con C#.
- 1.3.2.2 Portal público en Angular con renderizado en servidor (SSR), para SEO.
- 1.3.2.3 Administración en React: roles, permisos, configuración, promociones y facturación.
- 1.3.2.4 SQL Server, MongoDB, Redis, RabbitMQ, CQRS, réplicas y balanceo de carga.

1.3.3 La entrega es incremental, al estilo Scrum, con un Spec por entregable usable. El plan completo es:

| Spec | Entregable |
|---|---|
| 0 | Fundación y arquitectura (en curso) |
| 1 | Identidad y multi-tenant: usuarios, roles, permisos y JWT |
| 2 | Catálogo de productos y servicios |
| 3 | Portal Angular con SEO |
| 4 | Administración React |
| 5 | Pedidos y carrito |
| 6 | Promociones |
| 7 | Facturación y pagos |
| 8 | Inventario y reportes |

## 1.4 Los 11 requisitos del Spec 0

| N.º | Requisito | Idea principal |
|---|---|---|
| 1 | Estructura de la solución | Clean Architecture, un proyecto por capa, versión de .NET centralizada |
| 2 | API Gateway y balanceo | Un único punto de entrada, reparto entre instancias y retirada de las que fallan |
| 3 | CQRS | Comandos a SQL Server, consultas a MongoDB, eventos entre ambos |
| 4 | Persistencia | EF Core con migraciones, MongoDB, lecturas redirigibles a una réplica |
| 5 | Caché con Redis | Abstracción de caché con claves que incluyen el tenant |
| 6 | Mensajería asíncrona | Reintentos, cola de errores, consumidores idempotentes |
| 7 | Multi-tenancy base | Aislamiento por `TenantId` en SQL, MongoDB, Redis y eventos |
| 8 | Observabilidad y errores | Logs estructurados, health checks, ProblemDetails, OpenTelemetry |
| 9 | Entorno local reproducible | Docker Compose, secretos fuera del código |
| 10 | Integración continua | GitHub Actions |
| 11 | Despliegue de pruebas en Linux | VM Ubuntu 22.04 con Docker, perfiles de Compose, límites de memoria |

## 1.5 Cómo se trabajó

1.5.1 Se partió de una conversación para fijar alcance, tecnologías y decisiones. Las decisiones están en [decisiones.md](decisiones.md).

1.5.2 Los requisitos se escribieron primero, luego el diseño y por último las tareas. Cada documento se aprobó antes de pasar al siguiente.

1.5.3 Se aplicó numeración jerárquica a todos los documentos, por pedido del usuario, para poder referenciar cualquier título o párrafo.

1.5.4 Se creó el archivo de steering para que el contexto sobreviva a una sesión nueva o a un cambio de laptop, ya que el historial del chat no se comparte entre equipos.

## 1.6 Documentos de este grupo

1.6.1 [Decisiones tomadas](decisiones.md): qué se decidió, por qué y qué alternativa se descartó.

1.6.2 [Plan de tareas del Spec 0](plan-de-tareas.md): los 10 grupos y su estado.
