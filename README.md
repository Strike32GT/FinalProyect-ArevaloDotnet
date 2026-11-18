# Riku

Riku es una aplicación web para explorar museos nacionales y privados, reservar entradas y administrarlas. Se desarrolla como proyecto final de curso para demostrar una integración completa entre React, ASP.NET Core y SQL Server.

## Equipo del proyecto

- **Fernando Mas**
- **Leonardo Olortegui**

**Docente del curso .NET:** Edwin Arevalo.

## Alcance del MVP

El flujo principal será:

```text
Explorar museos
→ consultar detalle y disponibilidad
→ elegir una sesión y tipos de entrada
→ crear la reserva
→ simular el pago cuando corresponda
→ emitir boletos
→ consultar o validar la entrada
```

Roles:

- **Visitante:** consulta museos, realiza reservas y accede a sus boletos.
- **Administrador:** gestiona museos, sesiones, tarifas, reservas y validaciones.

Los pagos, correos y validaciones externas se simularán. El MVP no integrará una pasarela financiera real.

## Tecnologías

### Stack visual

<table>
  <tr>
    <td align="center"><img src="docs/assets/technologies/react.svg" width="52" alt="React"><br><strong>React 19</strong></td>
    <td align="center"><img src="docs/assets/technologies/typescript.svg" width="52" alt="TypeScript"><br><strong>TypeScript</strong></td>
    <td align="center"><img src="docs/assets/technologies/vite.svg" width="52" alt="Vite"><br><strong>Vite</strong></td>
    <td align="center"><img src="docs/assets/technologies/tailwind.svg" width="52" alt="Tailwind CSS"><br><strong>Tailwind CSS v4</strong></td>
    <td align="center"><img src="docs/assets/technologies/dotnet.svg" width="52" alt=".NET"><br><strong>ASP.NET Core .NET 10</strong></td>
    <td align="center"><img src="docs/assets/technologies/sql-server.svg" width="52" alt="SQL Server"><br><strong>SQL Server</strong></td>
    <td align="center"><img src="docs/assets/technologies/docker.svg" width="52" alt="Docker"><br><strong>Docker Compose</strong></td>
  </tr>
</table>

Los íconos anteriores se encuentran versionados localmente en `docs/assets/technologies/`; el frontend ya usa React, TypeScript, Vite y Tailwind. ASP.NET Core, EF Core, SQL Server y Docker Compose corresponden a la siguiente etapa del monolito modular.

| Área | Tecnología |
|---|---|
| Frontend | React 19, TypeScript, Vite y Tailwind CSS v4 |
| Backend | ASP.NET Core .NET 10 |
| Persistencia | Entity Framework Core |
| Base de datos | SQL Server |
| API | HTTP JSON documentada con OpenAPI |
| Contenedores | Docker Compose en una etapa posterior |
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

## Organización del repositorio

El código se mantiene en un monorepo. Monorepo describe la organización en Git y no la arquitectura del backend.

```text
ProyectFinalDotnet/
├── frontend-riku/       # SPA React existente
├── backend-riku/        # Solución .NET futura
├── docs/                # Diagramas complementarios
└── *.md                 # Documentación y reglas del proyecto
```

## Estado actual

- El frontend inicia con login/registro y contiene entornos diferenciados de visitante y administrador, rutas, paginación local, carrito lateral, catálogo, noticias, pago simulado, reservas, boletos y CRUD en memoria.
- El logo de Riku se encuentra en `frontend-riku/src/assets/riku-logo-concept.png`.
- La arquitectura, el modelo relacional y los patrones están documentados.
- El backend, SQL Server, Docker Compose, migraciones y pruebas se implementarán en las siguientes etapas.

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

Riku utilizará SQL Server con un modelo para usuarios, roles, museos, horarios, sesiones, tarifas, reservas, pagos simulados, boletos y auditoría.

- [Modelo, relaciones y reglas](DATABASE.md)
- [ERD interactivo](docs/diagrams/database/riku-erd.html)

## Documentación

| Documento | Contenido |
|---|---|
| [ARCHIDECTURE.md](ARCHIDECTURE.md) | Arquitectura del sistema, módulos y alternativas evaluadas. |
| [DATABASE.md](DATABASE.md) | Tablas, relaciones, restricciones y consistencia de cupos. |
| [PTR_DESIGN.md](PTR_DESIGN.md) | Patrones de implementación de frontend y backend. |
| [MEMORY.md](MEMORY.md) | Contexto estable, decisiones y estado actual. |
| [COMMANDS.md](COMMANDS.md) | Comandos disponibles y previstos. |
| [COMMIT.md](COMMIT.md) | Staging por propósito y convención de commits. |
| [AGENTS.md](AGENTS.md) | Orquestación de agentes, skills y sincronización documental. |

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
