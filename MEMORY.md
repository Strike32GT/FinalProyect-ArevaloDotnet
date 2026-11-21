# Memoria del proyecto Riku

## Objetivo

Construir como proyecto final de curso una aplicación web para explorar museos nacionales y privados, reservar entradas y administrarlas. El objetivo es demostrar integración entre React, ASP.NET Core y SQL Server con un flujo funcional y defendible académicamente.

## Decisiones confirmadas

- Nombre del producto: **Riku**.
- Arquitectura del backend: **monolito modular**.
- Organización del código: monorepo. Esto no define la arquitectura.
- Frontend: React, TypeScript y Vite en `frontend-riku/`.
- Backend: ASP.NET Core .NET 10 en `backend-riku/`.
- Persistencia: Entity Framework Core y SQL Server.
- SQL Server se ejecuta con Docker Compose (edición Express por defecto).
- Roles: `Visitante` y `Administrador`.
- Pagos: simulados; no habrá pasarela real en el MVP.
- Base de datos, código y contratos en inglés; documentación en español.
- Nombre solicitado del documento arquitectónico: `ARCHIDECTURE.md`.
- `.agents/` conserva las skills instaladas: no se ignora y nunca se agrega a staging o a commits.

## Módulos del backend

1. `Identity`: usuarios, roles y autorización.
2. `Catalog`: museos, imágenes y horarios.
3. `Scheduling`: sesiones, cupos, tipos y precios.
4. `Reservations`: reservas, detalles y pago simulado.
5. `Ticketing`: emisión y validación de entradas.
6. `Administration`: operaciones del panel y auditoría.

## Estado actual

- `frontend-riku/` contiene una SPA React con Tailwind CSS v4 y React Router. Inicia en login/registro y usa datos simulados para catálogo, sesiones, carrito, pago, reservas, boletos, perfil y panel CRUD.
- Los listados del frontend tienen paginación local; al integrar API deberán solicitar páginas, no colecciones completas.
- El navbar, footer y flujos de visitante son distintos del entorno administrativo. El carrito actual es un drawer reutilizable y las entradas simuladas distinguen adulto, niño y adulto mayor. El inicio prioriza un catálogo editorial sin filtros, rota ocho cartas y muestra cinco a la vez; la búsqueda y filtros quedan en el directorio `/museos` (seis museos por página). Configuración de visitante usa un sidebar y permite editar solo nombres, apellidos y correo. Las entradas incluyen categoría y se pueden imprimir/guardar como PDF. En administración, Horarios reemplaza a Sesiones, Reservas muestra cantidad y detalle de tickets, y Validar código se abre bajo demanda. Los formularios de CRUD y las confirmaciones de eliminación se presentan en modales; los módulos administrativos animan su entrada.
- Las notificaciones, el carrusel de noticias, la imagen familiar y las cartas del inicio son recursos de interfaz; no representan datos de backend.
- El logo de Riku está en `frontend-riku/src/assets/riku-logo-concept.png`.
- `backend-riku/` contiene la solución `Riku.sln` con los proyectos `Riku.Domain`, `Riku.Application`, `Riku.Infrastructure` y `Riku.Api`, organizados internamente por los seis módulos. La referencia de endpoints está en `backend-riku/README.md`.
- Autenticación con JWT HS256 y roles `Visitor`/`Administrator`; los tokens se invalidan si la cuenta se desactiva o cambia de rol.
- Reservations usa `ISessionBookingService` (Scheduling) para cupos y precios, y publica `IReservationEventHandler` para que Ticketing emita o anule boletos en la misma transacción.
- Las reservas pagadas quedan `Pending` 15 minutos; `ReservationExpirationWorker` las vence y devuelve cupos. Las reservas gratuitas se confirman al crearse.
- La migración `InitialCreate` y `docker-compose.yml` (`sqlserver` + `api`) existen. Los secretos se configuran en `.env` (plantilla `.env.example`) o en secretos de usuario.
- Pruebas: 39 unitarias de dominio y 15 de integración con Testcontainers contra SQL Server real.
- El frontend todavía no consume la API: hace falta un cliente HTTP y traducir los valores en español a los enums en inglés.
- No existen aún pruebas de navegador ni de rendimiento.

## Flujo principal del MVP

```text
Explorar museos
→ consultar detalle y disponibilidad
→ seleccionar sesión y entradas
→ crear reserva
→ simular pago cuando corresponda
→ emitir boletos
→ consultar o validar entrada
```

## Fuentes de verdad

- Arquitectura y límites: `ARCHIDECTURE.md`.
- Modelo relacional: `DATABASE.md` y su ERD interactivo.
- Patrones de implementación: `PTR_DESIGN.md`.
- Comandos: `COMMANDS.md`.
- Commits locales: `COMMIT.md`.
- Orquestación de agentes y skills: `AGENTS.md`.

Si este archivo contradice un documento técnico, prevalece el documento técnico y luego se actualiza esta memoria.

## Próximas etapas previstas

1. Sustituir el estado simulado y la paginación local del frontend por un cliente HTTP paginado con los contratos de la API.
2. Regenerar el HTML de Archify (`docs/diagrams/database/riku-erd.html`) desde `candidate.json`, que ya incluye `CancelledAt` y las columnas opcionales.
3. Incorporar pruebas de rendimiento con k6 en `tests/performance/`.

## Mantenimiento

Actualizar este archivo cuando cambie una decisión persistente, el alcance o el estado general. No registrar contraseñas, tokens, cadenas de conexión reales ni datos personales.

