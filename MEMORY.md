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
- Pagos: Stripe Checkout solo en modo de prueba y Yape simulado; no se procesan pagos reales.
- Base de datos, código y contratos en inglés; documentación en español.
- Nombre solicitado del documento arquitectónico: `ARCHIDECTURE.md`.
- `.agents/` conserva las skills instaladas: no se ignora y nunca se agrega a staging o a commits.

## Módulos del backend

1. `Identity`: usuarios, roles y autorización.
2. `Catalog`: museos, imágenes y horarios.
3. `Scheduling`: sesiones, cupos, tipos y precios.
4. `Reservations`: reservas, detalles, Stripe de prueba y Yape simulado.
5. `Ticketing`: emisión y validación de entradas.
6. `Administration`: operaciones del panel, analítica, auditoría y noticias editoriales.

## Estado actual

- `frontend-riku/` contiene una SPA React con Tailwind CSS v4, React Router y Chart.js. Un cliente HTTP consume el backend con JWT para autenticación, catálogo, sesiones, carrito/reservas, Stripe de prueba, Yape simulado, entradas y perfil. El panel administra las operaciones publicadas por la API.
- La interfaz pagina localmente los resultados recibidos; hoy solicita hasta 100 por consulta, límite máximo admitido por la API. Si el catálogo supera ese tamaño, la UI deberá coordinar la página con el backend.
- El navbar, footer y flujos de visitante son distintos del entorno administrativo. El carrito es un drawer reutilizable y las entradas de API distinguen adulto, niño y adulto mayor. El inicio prioriza un catálogo editorial sin filtros, rota ocho cartas y muestra cinco a la vez; `/museos` permite búsqueda y filtros (ocho museos por página). Configuración de visitante usa un sidebar y permite editar nombres, apellidos y correo. Las entradas incluyen categoría y se pueden imprimir/guardar como PDF. En administración, Horarios reemplaza a Sesiones, Tarifas conserva el historial de precios, Reservas muestra cantidad y detalle de tickets, y Validar código se abre bajo demanda. Los formularios CRUD y las confirmaciones se presentan en modales.
- Las notificaciones, el carrusel de noticias, la imagen familiar y las cartas del inicio son recursos de interfaz; no representan datos de backend.
- El logo de Riku está en `frontend-riku/src/assets/riku-logo-concept.png`.
- `backend-riku/` contiene la solución `Riku.sln` con los proyectos `Riku.Domain`, `Riku.Application`, `Riku.Infrastructure` y `Riku.Api`, organizados internamente por los seis módulos. La referencia de endpoints está en `backend-riku/README.md`.
- El modelo SQL Server documenta 16 tablas; el ERD interactivo actualizado está en `docs/diagrams/database/riku-erd.html`. El flujo interactivo de comunicación SPA → API → módulos → EF Core → SQL Server, con Google y Stripe, está en `docs/diagrams/architecture/riku-system-flow.html`.
- Autenticación con JWT HS256 y roles `Visitor`/`Administrator`; los tokens se invalidan si la cuenta se desactiva o cambia de rol. La administración elimina físicamente usuarios sin reservas ni validaciones; rechaza borrar cuentas con historial operativo para preservar la integridad referencial.
- Reservations usa `ISessionBookingService` (Scheduling) para cupos y precios, y publica `IReservationEventHandler` para que Ticketing emita o anule boletos en la misma transacción. Ante un conflicto de cupo, el frontend conserva el carrito y vuelve a cargar la disponibilidad publicada.
- Las reservas pagadas quedan `Pending` 30 minutos; `ReservationExpirationWorker` las vence y devuelve cupos. Las reservas gratuitas se confirman al crearse. Stripe se confirma únicamente por webhook firmado; Yape permite simular aprobación o rechazo.
- Los museos nacionales son gratuitos, pero mantienen la reserva obligatoria y el control de cupos; la API fuerza el precio resuelto a `0.00` y emite las entradas al confirmar la reserva gratuita.
- La migración `InitialCreate` y `docker-compose.yml` (solo SQL Server, contenedor `Riku`) existen. La API se ejecuta en terminal; conserva su Dockerfile para otra etapa. SQL Server y la API locales ya iniciaron y se comprobó el proxy de Vite. El seeder sincroniza 13 museos solicitados con sus URL de imagen y retira del catálogo público `Museo Central`, `Museo Central - MUCEN` y `Museo Amano`, conservando su historial si lo hubiera.
- La conexión y el administrador inicial se guardan en Secret Manager de .NET. No registrar valores de secretos.
- Se creó el cliente OAuth web `Riku Web - Local` en Google Cloud con el origen autorizado `http://localhost:5173`. Su Client ID está solo en Secret Manager como `Google:ClientId`; no se incorporó ningún secreto al repositorio.
- Inicio de sesión y registro integran Google Identity Services. La SPA pide el Client ID público a la API y envía exclusivamente el ID token; `GoogleIdentityValidator` verifica firma, audiencia, emisor, vencimiento y correo verificado antes de emitir el JWT propio de Riku.
- Stripe cuenta con una clave restringida de prueba y un secreto de firma de webhook, ambos guardados solo en Secret Manager. La moneda de las reservas y de Stripe Checkout es `PEN`; no se cambió la moneda de liquidación BRL de la cuenta. Stripe está habilitado para pruebas locales con Stripe CLI reenviando exclusivamente `checkout.session.completed` a `http://localhost:5181/api/payments/stripe/webhook`; la CLI debe permanecer activa durante la prueba.
- Administration expone analítica desde SQL Server para periodos Semanal (7), Mensual (30) y Anual (90). Resumen combina indicadores, tendencia y distribución; Museos, Horarios, Tarifas, Reservas y Usuarios tienen pestañas Gestión/Estadísticas enlazables mediante `vista` y `periodo`. Los gráficos se cargan de forma diferida, muestran tablas semánticas alternativas y nunca sustituyen un error de API con cifras ficticias. Los reportes PDF/Excel se generan bajo demanda por módulo; el resumen genera páginas/hojas separadas para todos los módulos.
- La foto de perfil se toma exclusivamente de la identidad Google validada por el backend y se expone como `Users.AvatarUrl`; las noticias se administran desde `Administration`, se persisten en `NewsArticles` y el portal público solo consulta las publicadas.
- La verificación automatizada incluye pruebas de cálculo de variaciones y contratos/autorización de los seis endpoints de analítica, además de lint y build del frontend y build del backend.
- En el entorno local actual, `dotnet test` no alcanza a conectar con `testhost` después de 90 segundos; el incidente está documentado como `BUG-2026-007`. La restauración de paquetes sí funciona y el frontend pasa lint y build.
- El frontend ya no contiene datos ficticios de una visitante; el menú de perfil y la descarga de entradas muestran los datos de la sesión autenticada. Cada entrada se descarga con su QR local, que codifica exclusivamente su código de validación, y la tarjeta permite girar para visualizarlo. El carrito usa la clave de cada línea para actualizar cantidades por tipo de entrada y permite varias sesiones cuando todos los museos son nacionales o todos son privados; cada sesión genera su propia reserva. Para múltiples privadas, Yape simulado procesa las reservas del conjunto; Stripe conserva una reserva por Checkout.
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

1. Añadir pruebas de navegador para login, reserva y administración.
2. Incorporar pruebas de rendimiento con k6 en `tests/performance/`.

## Mantenimiento

Actualizar este archivo cuando cambie una decisión persistente, el alcance o el estado general. No registrar contraseñas, tokens, cadenas de conexión reales ni datos personales.

