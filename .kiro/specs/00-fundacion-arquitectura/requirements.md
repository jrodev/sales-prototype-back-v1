# 1. Spec 0: Fundación y arquitectura inicial

## 1.1 Introducción

1.1.1 Este documento define los requisitos de la base técnica de la plataforma de ventas de productos y servicios (B2B y B2C) para múltiples empresas (multi-tenant).

1.1.2 Este Spec no entrega funcionalidades de negocio. Entrega la estructura sobre la que se construirán los Specs siguientes (identidad, catálogo, portal, admin, pedidos, promociones, facturación e inventario).

1.1.3 Convención de numeración: cada título, subtítulo, párrafo y subpárrafo lleva un número jerárquico único (por ejemplo, 3.2.1) para poder referenciarlo en comentarios y en tareas.

## 1.2 Supuestos por confirmar

1.2.1 Versión de plataforma: .NET 9 con C#, decisión del usuario. .NET 9 terminó su soporte el 10 de noviembre de 2026, por lo que se asume una migración posterior a .NET 10 (LTS) o superior. Ver los criterios 1.4.1.6 a 1.4.1.9.

1.2.2 Organización del código: monorepo (un único repositorio Git), con este workspace como raíz. Una solución .NET para el backend y los frontends en carpetas propias. Confirmado por el usuario.

1.2.3 El usuario trabaja en dos laptops: la laptop A tiene Docker Desktop, y la laptop B tiene VirtualBox con una VM Linux. Ambas usan contenedores Docker y comparten el código mediante el repositorio Git. Confirmado por el usuario.

1.2.3.1 VM de pruebas: Ubuntu Server 22.04, 8 GB de RAM y 40 GB de disco. Confirmado por el usuario.

1.2.3.2 La VM tiene 4 CPU. Confirmado por el usuario.

1.2.3.3 El repositorio remoto y el CI usan GitHub (GitHub Actions). Confirmado por el usuario.

1.2.4 Broker de mensajería: RabbitMQ con MassTransit. Confirmado por el usuario.

1.2.5 Multi-tenancy: base de datos compartida con columna `TenantId` y filtros globales; evolucionable a una base por tenant.

1.2.6 Las integraciones externas (pasarela de pago, facturación electrónica, correo) quedan fuera de este Spec.

1.2.7 Replicación y balanceo de carga se dejan configurados en el entorno local con Docker Compose. Kubernetes queda fuera de este Spec.

## 1.3 Glosario

1.3.1 **Tenant:** empresa cliente de la plataforma, con datos aislados de las demás.

1.3.2 **CQRS:** separación entre el modelo de escritura (comandos) y el de lectura (consultas).

1.3.3 **Gateway:** punto único de entrada HTTP que enruta y balancea las peticiones hacia los microservicios.

1.3.4 **Modelo de lectura:** copia desnormalizada de los datos, optimizada para consultas.

## 1.4 Requisitos

### 1.4.1 Requisito 1: Estructura de la solución

**Historia de usuario:** Como desarrollador, quiero una solución organizada por microservicios con capas consistentes, para añadir servicios nuevos sin rediseñar la base.

**Criterios de aceptación:**

1.4.1.1 La solución SHALL contener una carpeta por microservicio, una carpeta de componentes compartidos (building blocks) y una carpeta de infraestructura.

1.4.1.2 Cada microservicio SHALL separar sus capas en Domain, Application, Infrastructure y Api (Clean Architecture).

1.4.1.3 Las dependencias entre capas SHALL ir hacia el interior: Api e Infrastructure dependen de Application, y Application depende de Domain.

1.4.1.4 La solución SHALL compilar con un único comando desde la raíz del repositorio.

1.4.1.5 El repositorio SHALL incluir un servicio de ejemplo (plantilla) que sirva de referencia para los servicios siguientes.

1.4.1.6 La versión de .NET (`TargetFramework`) SHALL definirse en un único archivo `Directory.Build.props` en la raíz, y la versión del SDK SHALL fijarse en `global.json`.

1.4.1.7 Las versiones de los paquetes NuGet SHALL gestionarse de forma centralizada en `Directory.Packages.props`.

1.4.1.8 Los Dockerfiles y el pipeline de CI SHALL tomar la versión de .NET desde un parámetro único, para que cambiarla no requiera editar cada servicio.

1.4.1.9 El código SHALL evitar APIs marcadas como obsoletas, de modo que la migración a una versión posterior de .NET requiera solo cambios menores.

### 1.4.2 Requisito 2: API Gateway y balanceo de carga

**Historia de usuario:** Como consumidor de la API, quiero un único punto de entrada, para no conocer la ubicación de cada microservicio.

**Criterios de aceptación:**

1.4.2.1 El Gateway SHALL enrutar las peticiones al microservicio correspondiente según la ruta.

1.4.2.2 WHEN un microservicio tenga varias instancias, THE Gateway SHALL repartir las peticiones entre ellas.

1.4.2.3 IF una instancia no responde a su health check, THEN THE Gateway SHALL dejar de enviarle tráfico.

1.4.2.4 El Gateway SHALL propagar un identificador de correlación en cada petición.

### 1.4.3 Requisito 3: CQRS

**Historia de usuario:** Como desarrollador, quiero un patrón CQRS ya configurado, para que todos los servicios lo usen de forma uniforme.

**Criterios de aceptación:**

1.4.3.1 Los servicios SHALL procesar comandos y consultas mediante un mediador (MediatR) con handlers separados.

1.4.3.2 Los comandos SHALL escribir en SQL Server.

1.4.3.3 Las consultas SHALL leer de modelos de lectura en MongoDB.

1.4.3.4 WHEN un comando modifique datos, THE servicio SHALL publicar un evento de integración para actualizar el modelo de lectura.

1.4.3.5 Los comandos SHALL validarse (FluentValidation) antes de ejecutarse.

1.4.3.6 La plantilla SHALL demostrar el flujo completo: comando, evento, actualización del modelo de lectura y consulta.

### 1.4.4 Requisito 4: Persistencia

**Historia de usuario:** Como desarrollador, quiero bases de datos listas y con migraciones, para trabajar con un entorno reproducible.

**Criterios de aceptación:**

1.4.4.1 Cada servicio SHALL usar Entity Framework Core con migraciones sobre SQL Server.

1.4.4.2 Los servicios SHALL usar MongoDB para sus modelos de lectura.

1.4.4.3 WHEN el entorno local arranque, THE migraciones pendientes SHALL aplicarse de forma automática.

1.4.4.4 El entorno local SHALL incluir SQL Server con una réplica de solo lectura o, si no es viable en local, un diseño documentado para ella.

1.4.4.5 Las lecturas SHALL poder dirigirse a una réplica sin cambiar la lógica de negocio.

### 1.4.5 Requisito 5: Caché con Redis

**Historia de usuario:** Como desarrollador, quiero una caché distribuida, para reducir la carga sobre las bases de datos.

**Criterios de aceptación:**

1.4.5.1 Los servicios SHALL disponer de una abstracción de caché respaldada por Redis.

1.4.5.2 Las consultas SHALL poder declarar cachés con tiempo de expiración.

1.4.5.3 Las claves de caché SHALL incluir el `TenantId` para evitar fugas de datos entre tenants.

1.4.5.4 WHEN un evento modifique los datos cacheados, THE servicio SHALL invalidar las claves afectadas.

### 1.4.6 Requisito 6: Mensajería asíncrona

**Historia de usuario:** Como desarrollador, quiero comunicación por eventos entre servicios, para desacoplarlos.

**Criterios de aceptación:**

1.4.6.1 Los servicios SHALL publicar y consumir eventos mediante el broker de mensajería.

1.4.6.2 IF un consumidor falla, THEN THE sistema SHALL reintentar con espera creciente y, tras agotar los reintentos, enviar el mensaje a una cola de errores.

1.4.6.3 Los consumidores SHALL ser idempotentes ante mensajes duplicados.

1.4.6.4 Los eventos SHALL incluir el `TenantId` y el identificador de correlación.

### 1.4.7 Requisito 7: Multi-tenancy base

**Historia de usuario:** Como operador de la plataforma, quiero que cada empresa vea solo sus datos, para garantizar el aislamiento.

**Criterios de aceptación:**

1.4.7.1 Cada petición SHALL resolver el tenant actual (por cabecera o por el token) y exponerlo en un contexto accesible a toda la capa de aplicación.

1.4.7.2 IF una petición no identifica un tenant válido, THEN THE API SHALL rechazarla con un error 400 o 401.

1.4.7.3 Las entidades de tenant SHALL filtrarse por `TenantId` mediante filtros globales de EF Core.

1.4.7.4 Los modelos de lectura de MongoDB SHALL incluir el `TenantId` y filtrarse por él.

1.4.7.5 Los datos nuevos SHALL asignar automáticamente el `TenantId` actual al guardarse.

1.4.7.6 La plantilla SHALL incluir una prueba que demuestre que un tenant no puede leer datos de otro.

### 1.4.8 Requisito 8: Observabilidad y manejo de errores

**Historia de usuario:** Como desarrollador y operador, quiero trazas, logs y health checks, para diagnosticar problemas.

**Criterios de aceptación:**

1.4.8.1 Los servicios SHALL escribir logs estructurados que incluyan `TenantId` e identificador de correlación.

1.4.8.2 Cada servicio SHALL exponer endpoints de health check para sus dependencias (SQL Server, MongoDB, Redis y broker).

1.4.8.3 Los errores SHALL devolverse en formato ProblemDetails (RFC 7807).

1.4.8.4 Los servicios SHALL exponer trazas y métricas con OpenTelemetry.

### 1.4.9 Requisito 9: Entorno local reproducible

**Historia de usuario:** Como desarrollador, quiero levantar todo con un comando, para empezar a trabajar sin configuración manual.

**Criterios de aceptación:**

1.4.9.1 Un archivo Docker Compose SHALL levantar SQL Server, MongoDB, Redis, el broker, el Gateway y los servicios.

1.4.9.2 Cada servicio SHALL tener su Dockerfile.

1.4.9.3 La configuración sensible SHALL leerse de variables de entorno o de user-secrets, y nunca estar escrita en el código.

1.4.9.4 El repositorio SHALL incluir un README con los pasos para levantar, probar y detener el entorno.

### 1.4.10 Requisito 10: Integración continua

**Historia de usuario:** Como equipo, queremos validar cada cambio automáticamente, para mantener la calidad.

**Criterios de aceptación:**

1.4.10.1 Un pipeline de CI en GitHub Actions SHALL compilar la solución y ejecutar las pruebas en cada cambio.

1.4.10.2 IF la compilación o las pruebas fallan, THEN THE pipeline SHALL marcar el cambio como fallido.

1.4.10.3 El pipeline SHALL construir las imágenes Docker de los servicios.

### 1.4.11 Requisito 11: Despliegue de pruebas en Linux

**Historia de usuario:** Como equipo, queremos desplegar toda la plataforma en una máquina virtual Linux, para probarla en un entorno distinto al de desarrollo.

**Criterios de aceptación:**

1.4.11.1 El despliegue de pruebas SHALL ejecutarse en una VM Linux con Docker Engine y Docker Compose, y SHALL incluir los microservicios, el Gateway, SQL Server, MongoDB, Redis y RabbitMQ.

1.4.11.2 Las imágenes de los servicios SHALL construirse para Linux x64 y SHALL poder ejecutarse sin cambios en Windows (Docker Desktop) y en la VM.

1.4.11.3 El despliegue SHALL poder realizarse con un único comando o script desde la VM, usando un archivo de configuración de entorno propio de la VM (`.env`) que no se incluya en el repositorio.

1.4.11.4 El repositorio SHALL documentar los requisitos mínimos de la VM (CPU, memoria, disco) y la configuración de red de VirtualBox necesaria para acceder a los servicios desde Windows.

1.4.11.5 La documentación SHALL describir cómo actualizar el despliegue en la VM con una versión nueva de las imágenes.

1.4.11.6 Las réplicas y el balanceo de carga SHALL poder probarse en la VM levantando varias instancias de un mismo servicio.

1.4.11.7 El código SHALL llegar a la VM mediante `git pull` desde el repositorio, y las imágenes SHALL poder construirse en la propia VM con Docker Compose, sin depender de un registro de imágenes externo.

1.4.11.8 La configuración SHALL ser equivalente entre la laptop con Docker Desktop y la VM, de modo que el mismo `docker-compose` funcione en ambas con diferencias solo en el archivo `.env`.

1.4.11.9 La documentación SHALL indicar los límites de memoria de cada contenedor para que el conjunto completo funcione dentro de los 8 GB de la VM (por ejemplo, SQL Server limitado a 2 GB).

1.4.11.10 El entorno SHALL soportar un perfil reducido (por ejemplo, un solo microservicio más la infraestructura mínima) para desarrollar en equipos con pocos recursos.

## 1.5 Fuera de alcance

1.5.1 Funcionalidades de negocio (catálogo, pedidos, facturación, etc.).

1.5.2 Frontends Angular y React.

1.5.3 Autenticación y autorización completas (Spec 1). Aquí solo se resuelve el contexto de tenant.

1.5.4 Orquestación en Kubernetes.

1.5.5 Integraciones externas.
