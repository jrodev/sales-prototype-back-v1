# 1. Registro de decisiones

## 1.1 Cómo leer este registro

1.1.1 Cada decisión indica qué se eligió, el motivo y qué alternativa se consideró. Las decisiones de alcance las tomó el usuario. Las técnicas las propuso Kiro y el usuario las aprobó.

## 1.2 Decisiones

| N.º | Tema | Decisión | Motivo | Alternativa |
|---|---|---|---|---|
| 1 | Tipo de venta | B2B y B2C, para varias empresas | Requisito del negocio | Solo una de las dos |
| 2 | Organización del trabajo | Un Spec por entregable, estilo Scrum | Entregables usables y revisables | Un Spec único gigante |
| 3 | Repositorio | Monorepo en GitHub | Un solo lugar, cambios entre servicios en un commit, componentes compartidos simples | Un repositorio por servicio |
| 4 | Versión de .NET | .NET 9 | Decisión del usuario; es la versión instalada | .NET 10 LTS (recomendada por soporte) |
| 5 | Broker | RabbitMQ con MassTransit | Más simple de operar que Kafka para este caso | Kafka |
| 6 | Multi-tenancy | Base de datos compartida con columna `TenantId` y filtros globales | Es la opción más simple y se puede evolucionar | Una base de datos por tenant |
| 7 | CQRS | Escritura en SQL Server, lectura en MongoDB, eventos por RabbitMQ | Separa carga de lectura y escritura | Un solo almacén |
| 8 | Caché | Redis, con claves que incluyen el tenant | Evita fugas entre empresas | Caché en memoria |
| 9 | Réplica de SQL Server | Solo se documenta el diseño para producción | En contenedores consume demasiada memoria para la VM de 8 GB | Always On en local |
| 10 | Entorno de pruebas | VM Ubuntu Server 22.04 (8 GB, 4 CPU, 40 GB) con Docker | Entorno distinto al de desarrollo | Solo Docker Desktop |
| 11 | Despliegue en la VM | `git pull` y construcción de imágenes en la VM | Sin registro de imágenes externo | Registro de contenedores |
| 12 | Integración continua | GitHub Actions | El repositorio está en GitHub | Otro servicio de CI |
| 13 | Integraciones externas | Fuera de los primeros Specs | Dependen del país y del proveedor, aún sin definir | Definirlas ahora |
| 14 | Idioma y numeración | Documentos en español con numeración jerárquica | Preferencia del usuario | Sin numeración |
| 15 | Documentación | `.md` y `.html` con diseño, por grupo | Preferencia del usuario | Solo `.md` |
| 16 | Balanceo entre réplicas en Docker | Resolver DNS de YARP: un destino por IP | Sin él, YARP ve un solo destino y no puede repartir ni retirar réplicas concretas | Listar cada réplica a mano |
| 17 | Gateway sin destinos sanos | `HealthyAndUnknown`: responde 503 | Cumple el criterio 1.4.2.3 (no enviar tráfico a instancias que fallan) | `HealthyOrPanic` (valor por defecto de YARP), que reintenta con todas |
| 18 | Réplicas por perfil de Compose | Variable `SAMPLE_REPLICAS`, que fijan los scripts | Compose no permite variar `replicas` según el perfil | Servicio duplicado `sample-2` |
| 19 | Puertos en la VM | Solo Gateway y los dos paneles | Las bases de datos y los servicios quedan dentro de la red Docker | Publicar todo |
| 20 | RabbitMQ | 4.2 en lugar de 3.x | La línea 3.13 ya no tiene soporte de la comunidad | Mantener 3.13 |
| 21 | `Guid` en MongoDB | Representación estándar (UUID, subtipo 4), registrada en `AddMongo` | El driver 3.x la exige; es el formato interoperable | Representación heredada de C# (subtipo 3) |
| 22 | Reproceso de la cola de errores | Plugin shovel de RabbitMQ, a mano | Sin código adicional; se usa poco | Consumidor propio de reproceso |
| 23 | Framework de pruebas | xUnit 2.9.3 con sus aserciones | Licencia Apache-2.0 y soporte maduro de Testcontainers | FluentAssertions (licencia no comercial desde la v8) |
| 24 | Infraestructura de las pruebas de integración | Testcontainers: contenedores efímeros por ejecución | Repetible en la laptop y en GitHub Actions, sin depender del perfil `core` | Usar los contenedores de `docker-compose` |
| 25 | API en las pruebas del flujo | Una sola `WebApplicationFactory` por colección | Varias APIs competirían por la misma cola de RabbitMQ | Una API por prueba |
| 26 | Invalidación de la caché | Versión por recurso y tenant (`INCR`), aprobada por el usuario | Elimina la condición de carrera del borrado y el `SCAN` de Redis | Borrado de claves por prefijo (diseño original) |
| 27 | Política de memoria de Redis | `volatile-lru` | No expulsa los contadores de versión, que no expiran | `allkeys-lru` |

## 1.3 Decisión con riesgo conocido: .NET 9

1.3.1 El soporte de .NET 9 terminó el 10 de noviembre de 2026, de modo que ya no recibe parches de seguridad.

1.3.2 Se mantuvo por decisión del usuario, y se mitigó con criterios del Spec que facilitan migrar a una versión posterior: la versión se define en un solo archivo, los paquetes se gestionan de forma central, y los Dockerfiles y el CI toman la versión de un parámetro único.

1.3.3 Recomendación vigente: migrar a .NET 10 (LTS) cuando convenga. El procedimiento se documentará en la tarea 9.3.

## 1.4 Decisión con riesgo de licencias: MediatR y MassTransit

1.4.1 Las versiones recientes de MediatR (13 en adelante) y de MassTransit (9 en adelante) pasan a licencia comercial. Se fijaron MediatR 12.5.0 y MassTransit 8.5.12, que siguen abiertas. Ver [paquetes y licencias](../02-building-blocks/paquetes-y-licencias.md).

## 1.5 Supuestos confirmados por el usuario

1.5.1 Dos laptops: la laptop A con Docker Desktop, la laptop B con VirtualBox y la VM Linux.

1.5.2 La VM tiene Ubuntu Server 22.04, 8 GB de RAM, 4 CPU y 40 GB de disco.

1.5.3 El repositorio remoto es GitHub, y este directorio ya tiene `git` apuntando a `jrodev/sales-prototype-back-v1`.

## 1.6 Pendientes de decisión

1.6.1 Proveedor de pasarela de pago y facturación electrónica (depende del país). Se necesita antes del Spec 7.

1.6.2 Proveedor de correo.
