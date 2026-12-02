<p align="center">
  <img src="frontend-riku/src/assets/riku-logo-concept.png" width="460" alt="Logo de Riku">
</p>

<h1 align="center">Riku</h1>

<p align="center"><strong>Tu próxima historia empieza aquí.</strong></p>

<p align="center">Explora museos nacionales y privados, reserva entradas y accede a la cultura desde una sola plataforma.</p>

<p align="center"><strong>Demo pública:</strong> <a href="https://riku-museos.runasp.net">Web de Riku</a> · <a href="https://riku-museos-api.runasp.net">API de Riku</a></p>

Riku es el **proyecto final del curso de .NET**. Demuestra una integración completa entre React, ASP.NET Core y SQL Server mediante una SPA para visitantes y un panel administrativo.

## Equipo del proyecto

- **Fernando Mas**
- **Leonardo Olortegui**
- **David Unocc**
- **Aldy Montoya**
- **Enrique Oporto**

**Profesor del curso de .NET:** Edwin Arevalo.

## Alcance del MVP

El flujo principal será:

```text
Explorar museos
→ consultar detalle y disponibilidad
→ elegir una sesión y tipos de entrada
→ crear la reserva
→ pagar con Stripe de prueba o Yape simulado cuando corresponda
→ emitir boletos
→ consultar o validar la entrada
```

Roles:

- **Visitante:** consulta museos, realiza reservas y accede a sus boletos.
- **Administrador:** gestiona museos, horarios, tipos de entrada y su historial de tarifas, usuarios, reservas y validaciones.

Stripe Checkout se integra únicamente en modo de prueba; Yape permanece como simulación académica. No se procesan pagos reales ni se almacenan tarjetas.

Para validar el flujo de Stripe Checkout en sandbox se utilizan las [tarjetas de prueba oficiales de Stripe](https://docs.stripe.com/testing); no se deben introducir tarjetas reales.

Las entradas a museos nacionales son gratuitas, pero el visitante debe reservar una sesión con cupo disponible para recibir su boleto.

## Tecnologías

### Stack visual

<table>
  <tr>
    <td align="center" width="120"><img src="docs/assets/technologies/react.svg" width="56" alt="React"><br><strong>React 19</strong></td>
    <td align="center" width="120"><img src="docs/assets/technologies/typescript.svg" width="56" alt="TypeScript"><br><strong>TypeScript</strong></td>
    <td align="center" width="120"><img src="docs/assets/technologies/vite.svg" width="56" alt="Vite"><br><strong>Vite</strong></td>
    <td align="center" width="120"><img src="docs/assets/technologies/tailwind.svg" width="56" alt="Tailwind CSS"><br><strong>Tailwind CSS v4</strong></td>
    <td align="center" width="120"><img src="docs/assets/technologies/chartjs.svg" width="56" alt="Chart.js"><br><strong>Chart.js</strong></td>
  </tr>
  <tr>
    <td align="center" width="120"><img src="docs/assets/technologies/dotnet.svg" width="56" alt=".NET"><br><strong>ASP.NET Core<br>.NET 10</strong></td>
    <td align="center" width="120"><img src="docs/assets/technologies/ef-core.svg" width="56" alt="Entity Framework Core"><br><strong>EF Core 10</strong></td>
    <td align="center" width="120"><img src="docs/assets/technologies/sql-server.svg" width="56" alt="SQL Server"><br><strong>SQL Server</strong></td>
    <td align="center" width="120"><img src="docs/assets/technologies/docker.svg" width="56" alt="Docker"><br><strong>Docker Compose</strong></td>
    <td align="center" width="120"><img src="docs/assets/technologies/stripe.svg" width="56" alt="Stripe"><br><strong>Stripe</strong></td>
    <td align="center" width="120"><img src="docs/assets/technologies/google-oauth.svg" width="56" alt="Google OAuth"><br><strong>Google OAuth</strong></td>
  </tr>
</table>

Los íconos anteriores se encuentran versionados localmente en `docs/assets/technologies/`.

| Área | Tecnología |
|---|---|
| Frontend | React 19, TypeScript, Vite, Tailwind CSS v4 y Chart.js |
| Backend | ASP.NET Core .NET 10 (controllers, JWT, rate limiting, health checks) |
| Persistencia | Entity Framework Core 10 |
| Base de datos | SQL Server 2022 |
| API | HTTP JSON documentada con OpenAPI y Scalar |
| Pruebas | xUnit y Testcontainers (SQL Server real) |
| Contenedores | Docker Compose con SQL Server (`Riku`); la API corre en terminal |
| Rendimiento | k6, Prometheus y Grafana en una etapa posterior |

## Arquitectura

El backend seguirá una arquitectura de **monolito modular**: una API, un proceso ASP.NET Core, una base de datos SQL Server y un solo despliegue. Internamente se separará en módulos de negocio:

- Identity
- Catalog
- Scheduling
- Reservations
- Ticketing
- Administration

Las capas Domain, Application, Infrastructure y API se utilizarán dentro de los límites funcionales. La explicación y las alternativas evaluadas están en [ARCHIDECTURE.md](ARCHIDECTURE.md).

- [Diagrama interactivo de funcionamiento y comunicación](docs/diagrams/architecture/riku-system-flow.html)
- [Diagrama MER interactivo](docs/diagrams/database/riku-erd.html)

## Organización del repositorio

El código se mantiene en un monorepo. Monorepo describe la organización en Git y no la arquitectura del backend.

```text
ProyectFinalDotnet/
├── frontend-riku/       # SPA React
├── backend-riku/        # Solución .NET: monolito modular, migraciones y pruebas
├── docs/                # Diagramas complementarios
├── docker-compose.yml   # SQL Server únicamente; la API corre con dotnet run
├── .env.example         # Configuración local del contenedor SQL Server
└── *.md                 # Documentación y reglas del proyecto
```

## Estado actual

- El frontend React consume el catálogo, disponibilidad, autenticación, perfil, reservas, Stripe Checkout de prueba, Yape simulado y boletos de la API. Los datos dependen de que SQL Server y el backend estén activos.
- El backend está implementado en `backend-riku/` con los seis módulos: registro y login con JWT, catálogo, sesiones y tarifas, reservas con control de cupos, Stripe de prueba, Yape simulado, vencimiento automático, emisión y validación de boletos, analítica administrativa y auditoría. La referencia de endpoints está en [backend-riku/README.md](backend-riku/README.md).
- La demostración académica está desplegada en MonsterASP: [frontend](https://riku-museos.runasp.net), [API](https://riku-museos-api.runasp.net) y [health check](https://riku-museos-api.runasp.net/health/live). Ambos orígenes fuerzan HTTPS; la base SQL Server restaurada, Google OAuth y el webhook de Stripe en modo prueba se configuran fuera del repositorio.
- La migración `InitialCreate` crea el modelo completo de SQL Server. Los datos de demostración se cargan en desarrollo y el administrador inicial se configura con Secret Manager de .NET.
- La analítica administrativa consulta SQL Server mediante agregaciones EF Core para periodos Semanal (7 días), Mensual (30 días) y Anual (90 días). Resumen combina indicadores con tendencias y distribuciones, mientras Museos, Horarios, Tarifas, Reservas y Usuarios ofrecen vistas de Gestión y Estadísticas enlazables.
- Las estadísticas usan Chart.js solo como representación: incluyen estados de carga, error y vacío, indicadores de variación y una tabla semántica alternativa por gráfico. Desde cada vista analítica se puede generar el reporte del módulo en PDF o Excel; el reporte de Resumen incorpora una sección u hoja por módulo.
- Las pruebas unitarias y de integración cubren el dominio, reservas concurrentes, autorización y contratos de analítica contra SQL Server real.
- El panel de horarios edita fecha, hora y aforo; el módulo Tarifas administra los tipos de entrada y crea nuevas tarifas conservando el historial.
- Pendiente: pruebas de navegador y de rendimiento con k6.
- El logo de Riku se encuentra en `frontend-riku/src/assets/riku-logo-concept.png`.

## Inicio rápido del backend

Requisitos: Docker, SQL Server en contenedor y SDK .NET 10. Desde la raíz del repositorio:

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
docker compose up -d sqlserver
docker compose ps
dotnet user-secrets set "ConnectionStrings:Riku" "Server=127.0.0.1,1433;Database=Riku;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=true" --project backend-riku/src/Riku.Api
dotnet user-secrets set "Database:AdminEmail" "admin@riku.local" --project backend-riku/src/Riku.Api
dotnet user-secrets set "Database:AdminPassword" "<contraseña de 12+ caracteres>" --project backend-riku/src/Riku.Api
dotnet run --project backend-riku/src/Riku.Api/Riku.Api.csproj
```

La API queda en `http://localhost:5181`; Vite reenvía sus llamadas automáticamente. Para pruebas y migraciones, consulta [COMMANDS.md](COMMANDS.md). El [Dockerfile del backend](backend-riku/Dockerfile) se conserva, pero Compose no construye ni inicia esa imagen.

## Inicio rápido del frontend

Requisitos: Node.js y npm.

```powershell
Set-Location frontend-riku
npm ci
npm run dev
```

Comprobar calidad y compilación:

```powershell
npm run lint
npm run build
```

La lista completa, incluyendo comandos futuros del backend, Docker y rendimiento, está en [COMMANDS.md](COMMANDS.md).

## Base de datos

Riku utiliza SQL Server con un modelo para usuarios, roles, museos, horarios, sesiones, tarifas, reservas, pagos simulados, boletos y auditoría.

- [Modelo, relaciones y reglas](DATABASE.md)
- [ERD interactivo](docs/diagrams/database/riku-erd.html)

## Documentación

| Documento | Contenido |
|---|---|
| [backend-riku/README.md](backend-riku/README.md) | Estructura del backend, configuración, despliegue y endpoints. |
| [ARCHIDECTURE.md](ARCHIDECTURE.md) | Arquitectura del sistema, módulos y alternativas evaluadas. |
| [DATABASE.md](DATABASE.md) | Tablas, relaciones, restricciones y consistencia de cupos. |
| [Flujo interactivo de Riku](docs/diagrams/architecture/riku-system-flow.html) | Comunicación entre SPA, API, módulos, SQL Server, Google y Stripe. |
| [MER interactivo](docs/diagrams/database/riku-erd.html) | Modelo físico de las 17 tablas con claves, tipos y cardinalidades. |
| [PTR_DESIGN.md](PTR_DESIGN.md) | Patrones de implementación de frontend y backend. |
| [MEMORY.md](MEMORY.md) | Contexto estable, decisiones y estado actual. |
| [COMMANDS.md](COMMANDS.md) | Comandos disponibles y previstos. |
| [COMMIT.md](COMMIT.md) | Staging por propósito y convención de commits. |
| [AGENTS.md](AGENTS.md) | Orquestación de agentes, skills y sincronización documental. |
| [REPORT-BUG.md](REPORT-BUG.md) | Incidentes encontrados, causa raíz, solución y verificación. |

## Commits

Los commits se crean por apartado y entorno:

```text
{Apartado}({Entorno}): {descripción específica}
```

Ejemplo:

```text
Reservations(Backend): Crea reservas con control transaccional de cupos
```

No se utiliza `git add .` ni se agregan carpetas globales como `src/`. Consultar [COMMIT.md](COMMIT.md) antes de preparar un commit.
