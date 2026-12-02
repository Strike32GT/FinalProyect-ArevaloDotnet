# Arquitectura de Riku

## Decisión

El backend de Riku utilizará una **arquitectura de monolito modular** sobre ASP.NET Core .NET 10. Se ejecutará como un solo proceso, expondrá una API HTTP, utilizará una base de datos SQL Server y se desplegará como una sola unidad.

El frontend será una SPA independiente construida con React, TypeScript y Vite. Que el frontend y el backend estén en carpetas diferentes no convierte al backend en microservicios.

## Arquitectura del sistema

```mermaid
flowchart LR
    Visitor[Visitante]
    Admin[Administrador]
    Frontend[SPA React + TypeScript + Vite]

    subgraph Backend[Monolito modular ASP.NET Core .NET 10]
        Api[API HTTP]
        Modules[Módulos de negocio]
        Jobs[Procesos internos en segundo plano]
        Api --> Modules
        Jobs --> Modules
    end

    Sql[(SQL Server)]

    Visitor --> Frontend
    Admin --> Frontend
    Frontend -->|HTTPS + JSON| Api
    Modules -->|EF Core| Sql
```

Características que definen esta arquitectura:

- Un único proceso ASP.NET Core.
- Una sola API pública.
- Una única base de datos SQL Server.
- Un despliegue del backend.
- Módulos internos con responsabilidades y dependencias explícitas.
- Comunicación entre módulos dentro del proceso, sin llamadas HTTP internas.

**Ver más detalles:** consulta el [diagrama interactivo de funcionamiento y comunicación de Riku](docs/diagrams/architecture/riku-system-flow.html). Permite recorrer el flujo principal, la autenticación con Google y la confirmación de pagos con Stripe mediante vistas guiadas.

## Módulos del backend

```mermaid
flowchart TB
    Api[Host y API]

    subgraph Monolith[Monolito modular]
        Identity[Identity]
        Catalog[Catalog]
        Scheduling[Scheduling]
        Reservations[Reservations]
        Ticketing[Ticketing]
        Administration[Administration]
    end

    Database[(SQL Server)]

    Api --> Identity
    Api --> Catalog
    Api --> Scheduling
    Api --> Reservations
    Api --> Ticketing
    Api --> Administration

    Reservations --> Identity
    Reservations --> Scheduling
    Reservations --> Catalog
    Ticketing --> Reservations
    Administration --> Identity
    Administration --> Catalog
    Administration --> Reservations
    Administration --> Ticketing

    Identity --> Database
    Catalog --> Database
    Scheduling --> Database
    Reservations --> Database
    Ticketing --> Database
    Administration --> Database
```

| Módulo | Responsabilidad | Tablas principales |
|---|---|---|
| `Identity` | Registro, acceso, roles y autorización. | `Users`, `Roles`, `UserRoles` |
| `Catalog` | Información pública, imágenes y horarios de museos. | `Museums`, `MuseumImages`, `OpeningHours` |
| `Scheduling` | Sesiones, capacidad, tipos y precios. | `VisitSessions`, `TicketTypes`, `TicketPrices` |
| `Reservations` | Reserva, detalles, Stripe Checkout de prueba y Yape simulado. | `Reservations`, `ReservationItems`, `Payments` |
| `Ticketing` | Emisión y validación de entradas. | `Tickets`, `TicketScans` |
| `Administration` | Operaciones administrativas, analítica, auditoría y contenido editorial. | `AuditLogs`, `NewsArticles` y consultas de los demás módulos |

Los módulos pueden consultar la misma base de datos mediante EF Core, pero cada entidad y regla tiene un módulo propietario. Un módulo no modificará directamente las entidades internas de otro; solicitará la operación mediante su servicio o contrato de aplicación.

Stripe es una integración externa del módulo `Reservations`, no un microservicio de Riku: el backend crea Checkout Sessions mediante un adaptador de Infrastructure y solo confirma pagos al recibir un webhook firmado. Yape permanece como estrategia simulada dentro del proceso.

## Organización interna de un módulo

Las capas son una técnica interna para ordenar dependencias. No constituyen la arquitectura de despliegue de Riku.

```mermaid
flowchart LR
    Endpoint[Controller o Endpoint]
    Application[Application: casos de uso y DTO]
    Domain[Domain: entidades y reglas]
    Infrastructure[Infrastructure: EF Core y adaptadores]
    Database[(SQL Server)]

    Endpoint --> Application
    Application --> Domain
    Infrastructure --> Application
    Infrastructure --> Domain
    Infrastructure --> Database
```

Reglas de dependencia:

- `Domain` no depende de ASP.NET Core, EF Core ni SQL Server.
- `Application` coordina casos de uso y depende de `Domain`.
- `Infrastructure` implementa persistencia y servicios requeridos por `Application`.
- La API recibe HTTP, autoriza la operación y delega el caso de uso.
- Las reglas de negocio no se implementan en controllers ni componentes React.

## Organización del repositorio

Riku utiliza un **monorepo**. Este término describe dónde se almacena el código, no la arquitectura del sistema.

```text
ProyectFinalDotnet/
├── frontend-riku/              # SPA React
├── backend-riku/               # Solución .NET del monolito modular
│   ├── src/Riku.Domain/        # Entidades y reglas por módulo
│   ├── src/Riku.Application/   # Casos de uso, DTO y contratos entre módulos
│   ├── src/Riku.Infrastructure/# EF Core, migraciones, JWT, Stripe/Yape, procesos internos
│   ├── src/Riku.Api/           # Host ASP.NET Core y controllers
│   └── tests/                  # Pruebas unitarias e integración
├── docs/                       # Diagramas complementarios
├── docker-compose.yml          # SQL Server en el contenedor Riku; API con dotnet run
├── AGENTS.md
├── ARCHIDECTURE.md
├── DATABASE.md
├── PTR_DESIGN.md
└── README.md
```

`frontend-riku` y `backend-riku` son dos aplicaciones dentro del mismo repositorio. El monolito modular está implementado en `backend-riku`: las capas son proyectos y, dentro de cada capa, cada módulo tiene su propia carpeta (`Identity`, `Catalog`, `Scheduling`, `Reservations`, `Ticketing` y `Administration`). Así se conservan juntas las reglas de un módulo y se respeta la regla de dependencia `Api → Infrastructure → Application → Domain`.

## Alternativas evaluadas

### Monolito organizado únicamente por capas

Una estructura global `Controllers/Services/Repositories/Entities` es sencilla al inicio, pero dispersa una funcionalidad entre carpetas técnicas. Para modificar reservas habría que recorrer varias áreas sin un límite funcional claro.

Riku sí empleará capas, pero dentro de módulos de negocio. Esto mantiene juntas las reglas, casos de uso, persistencia y endpoints relacionados con una capacidad.

### Microservicios

Requerirían servicios desplegables independientes, contratos de red, tolerancia a fallos, autenticación entre servicios, observabilidad distribuida y estrategias de consistencia eventual. El alcance académico, el equipo y la carga esperada no justifican ese costo.

Los límites modulares permiten explicar cómo podría extraerse un servicio en el futuro sin asumir esa complejidad ahora.

### Microkernel

El microkernel es adecuado cuando existe un núcleo estable ampliado mediante plugins instalables. Riku no necesita que terceros incorporen módulos dinámicamente; sus capacidades están definidas por el dominio de museos y reservas.

### Arquitectura orientada a eventos

Riku puede utilizar eventos internos para reaccionar a una reserva confirmada y emitir boletos, pero no necesita un broker ni una plataforma distribuida. Los eventos internos son un mecanismo de colaboración dentro del monolito, no la arquitectura principal.

### Clean Architecture o arquitectura hexagonal

Sus principios de inversión de dependencias y aislamiento del dominio se aplicarán dentro de los módulos. Se consideran reglas de diseño interno compatibles con el monolito modular, no una alternativa de despliegue.

## Consecuencias de la decisión

Ventajas:

- Ejecución y depuración sencillas para un proyecto de curso.
- Transacciones ACID para cupos, reservas y pagos simulados.
- Límites funcionales que facilitan explicar y mantener el sistema.
- Un solo pipeline de despliegue para el backend.
- Posibilidad de extraer módulos en el futuro si aparece una necesidad real.

Compromisos:

- Los módulos comparten proceso y una falla no aislada puede afectar a toda la API.
- El backend escala como una unidad.
- Los límites dependen de convenciones, revisiones y pruebas de arquitectura.
- Las migraciones se coordinan en una única base de datos.

