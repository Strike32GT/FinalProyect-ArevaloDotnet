# Backend de Riku

API ASP.NET Core .NET 10 organizada como **monolito modular** con EF Core y SQL Server. La arquitectura y las decisiones están en [ARCHIDECTURE.md](../ARCHIDECTURE.md), el modelo en [DATABASE.md](../DATABASE.md) y los patrones en [PTR_DESIGN.md](../PTR_DESIGN.md).

## Estructura

```text
backend-riku/
├── Riku.sln
├── Directory.Build.props          # net10.0, nullable, analizadores; warnings como errores en Release
├── Dockerfile                     # imagen multi-etapa, usuario sin privilegios, puerto 8080
├── src/
│   ├── Riku.Domain/               # entidades y reglas; sin ASP.NET Core ni EF Core
│   │   └── Identity · Catalog · Scheduling · Reservations · Ticketing · Administration · Common (Result)
│   ├── Riku.Application/          # casos de uso, DTO y contratos entre módulos
│   ├── Riku.Infrastructure/       # DbContext, configuraciones, migraciones, JWT, Stripe/Yape, procesos
│   └── Riku.Api/                  # controllers, autenticación, ProblemDetails, OpenAPI, health checks
└── tests/
    ├── Riku.UnitTests/            # reglas de dominio
    └── Riku.IntegrationTests/     # API completa contra SQL Server en Docker (Testcontainers)
```

Cada capa contiene carpetas por módulo. Los módulos colaboran dentro del proceso:

- `Reservations` pide cupos y precios a `Scheduling` mediante `ISessionBookingService`.
- `Ticketing` reacciona a `IReservationEventHandler` (reserva confirmada o cancelada) emitiendo o anulando boletos en la misma transacción.
- `Administration` registra cambios de administradores en `AuditLogs` con un interceptor de EF Core.

## Ejecución de desarrollo (SQL Server en Docker, API en terminal)

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env } # define MSSQL_SA_PASSWORD una vez
docker compose up -d sqlserver
dotnet run --project backend-riku/src/Riku.Api/Riku.Api.csproj
```

- El contenedor de SQL Server se llama `Riku`; conserva sus datos en un volumen Docker.
- La API escucha en `http://localhost:5181` por el perfil `http` y aplica migraciones y datos de demostración en desarrollo.
- Configura la conexión, correo y contraseña del administrador mediante `dotnet user-secrets`; no copies secretos en `appsettings.json`.
- El [Dockerfile](Dockerfile) sigue preparado para construir la API en el futuro, pero el Compose de desarrollo no construye ni ejecuta esa imagen.
- SQL Server usa la edición `Express` por defecto (límite de 10 GB). Para otro despliegue, configura el host y credenciales de base de datos mediante opciones seguras.

## Configuración

| Clave | Descripción | Valor por defecto |
|---|---|---|
| `ConnectionStrings:Riku` | Cadena de SQL Server. | Obligatoria |
| `Jwt:SigningKey` | Clave HMAC de 32 bytes o más. | Obligatoria fuera de Development |
| `Jwt:AccessTokenMinutes` | Vigencia del token. | `60` |
| `Google:ClientId` | Client ID público del cliente web OAuth de Google. | Vacío; se configura con Secret Manager. |
| `Database:ApplyMigrationsOnStartup` | Migra al iniciar. | `false` |
| `Database:SeedDemoData` | Sincroniza el catálogo de museos de demostración al iniciar. | `false` |
| `Database:AdminEmail` / `AdminPassword` | Administrador inicial. | Vacíos |
| `Riku:TimeZone` | Zona IANA para "hoy" y el inicio de sesiones. | `America/Lima` |
| `Reservations:PendingMinutes` | Minutos antes de vencer una reserva pendiente. | `30` |
| `Stripe:Enabled` | Habilita Stripe Checkout. | `false` |
| `Stripe:SecretKey` / `WebhookSecret` | Clave secreta y firma de webhook de Stripe. | Vacíos; solo Secret Manager. |
| `Stripe:FrontendBaseUrl` | URL del frontend para retorno de Checkout. | `http://localhost:5173` |
| `Reservations:ExpirationIntervalSeconds` | Frecuencia del proceso de vencimiento. | `60` |
| `Ticketing:RequireVisitDate` | Acepta boletos solo el día de la visita. | `true` |
| `Cors:AllowedOrigins` | Orígenes del frontend. | `[]` |
| `RateLimiting:GlobalPermitPerMinute` | Solicitudes por minuto e IP. | `600` |
| `RateLimiting:AuthenticationPermitPerMinute` | Intentos de login/registro por minuto e IP. | `10` |
| `OpenApi:Enabled` | Publica OpenAPI y Scalar fuera de Development. | `false` |

## Endpoints

Todas las respuestas usan JSON con enums como texto. Los errores siguen `ProblemDetails` e incluyen `code` (por ejemplo `session.insufficient_capacity`). Los listados aceptan `page` y `pageSize` (máximo 100) y devuelven `{ items, page, pageSize, totalCount, totalPages }`.

### Públicos

| Método | Ruta | Uso |
|---|---|---|
| POST | `/api/auth/register` | Registro de visitante; devuelve token. |
| POST | `/api/auth/login` | Inicio de sesión. |
| GET | `/api/auth/google/config` | Client ID público para inicializar Google Identity Services. |
| POST | `/api/auth/google` | Verifica un ID token de Google y devuelve el JWT local. |
| GET | `/api/museums?search&type&district&city` | Catálogo paginado. |
| GET | `/api/museums/districts` | Distritos para filtros. |
| GET | `/api/museums/{idOrSlug}` | Detalle con imágenes y horario. |
| GET | `/api/museums/{id}/sessions?from&to&onlyAvailable` | Sesiones futuras con cupos y precios. |
| GET | `/api/museums/{id}/ticket-types?date` | Tipos de entrada con precio vigente. |
| GET | `/api/sessions/{id}` | Detalle de una sesión. |
| GET | `/health/live`, `/health/ready` | Salud del proceso y de la base. |

### Visitante autenticado (`Authorization: Bearer <token>`)

| Método | Ruta | Uso |
|---|---|---|
| GET/PUT | `/api/me` | Perfil: nombres, apellidos y correo. |
| PUT | `/api/me/password` | Cambio de contraseña. |
| POST | `/api/reservations` | `{ visitSessionId, items: [{ ticketTypeId, quantity }] }`. Las reservas de museos `National` se confirman sin pago, pero siguen requiriendo cupo. |
| GET | `/api/reservations/mine?status` | Mis reservas. |
| GET | `/api/reservations/{id}` | Detalle propio. |
| GET | `/api/reservations/payment-methods` | Disponibilidad de Stripe y Yape simulado. |
| POST | `/api/reservations/{id}/payments` | `{ method: "Yape", simulateRejection? }`. |
| POST | `/api/reservations/{id}/stripe-checkout` | Crea el Checkout alojado de Stripe para una reserva pendiente. |
| POST | `/api/reservations/{id}/cancel` | Cancela antes de la visita y devuelve cupos. |
| GET | `/api/tickets/mine?status&reservationId` | Mis entradas. |
| GET | `/api/tickets/{code}` | Detalle de una entrada propia. |

### Administrador

| Método | Ruta | Uso |
|---|---|---|
| GET | `/api/admin/dashboard?days=30` | Resumen por módulo, tendencias y distribución de reservas, comparado con el periodo anterior. |
| GET | `/api/admin/analytics/museums?days=30` | Actividad, ventas, ingresos, ranking, tipo y ocupación de museos. |
| GET | `/api/admin/analytics/sessions?days=30` | Capacidad, cupos, ocupación, tendencia y estados de horarios. |
| GET | `/api/admin/analytics/prices?days=30` | Tipos, precios vigentes, cambios y rangos de tarifas. |
| GET | `/api/admin/analytics/reservations?days=30` | Conversión, ingresos, evolución, estados y tipos de entrada. |
| GET | `/api/admin/analytics/users?days=30` | Visitantes, registros, actividad, roles y estados. |
| GET | `/api/admin/audit-logs` | Auditoría filtrable. |
| GET/POST/PUT/DELETE | `/api/admin/users[/{id}]` | Usuarios y roles; DELETE elimina físicamente una cuenta sin historial operativo. |
| GET/POST/PUT/DELETE | `/api/admin/museums[/{id}]` | Museos; DELETE desactiva. |
| POST/DELETE | `/api/admin/museums/{id}/images[/{imageId}]` | Galería. |
| PUT | `/api/admin/museums/{id}/opening-hours` | Horario semanal. |
| GET/POST | `/api/admin/museums/{id}/ticket-types` | Tipos de entrada con historial de precios. |
| PUT | `/api/admin/ticket-types/{id}` | Edita un tipo de entrada. |
| POST/DELETE | `/api/admin/ticket-types/{id}/prices[/{priceId}]` | Nueva tarifa o desactivación. |
| GET/POST/PUT/DELETE | `/api/admin/sessions[/{id}]` | Sesiones; DELETE solo sin reservas. |
| GET | `/api/admin/reservations` | Reservas con filtros de estado, museo, sesión y búsqueda. |
| POST | `/api/admin/reservations/{id}/confirm` | Confirmación manual de un pago fuera de línea. |
| POST | `/api/admin/reservations/{id}/cancel` | Cancelación administrativa. |
| GET | `/api/admin/tickets` | Entradas emitidas. |
| POST | `/api/admin/tickets/validate` | `{ code, notes? }`; siempre registra el intento. |
| GET | `/api/admin/tickets/{code}/scans` | Historial de validaciones. |

Los endpoints de analítica aceptan únicamente `days=7`, `30` o `90`; cualquier otro valor devuelve `400 ProblemDetails`. Los límites diarios se calculan en `America/Lima`, cada indicador comparable incluye valor actual, anterior y variación porcentual, y las consultas usan proyecciones y agrupaciones `AsNoTracking` sobre SQL Server.

## Correspondencia con el frontend

El frontend usa valores en español; la API mantiene el contrato en inglés:

| Frontend | API |
|---|---|
| `Nacional` / `Privado` | `National` / `Private` |
| `Pendiente` / `Confirmada` / `Cancelada` | `Pending` / `Confirmed` / `Cancelled` (además `Expired`) |
| `Vigente` / `Usado` | `Valid` / `Used` (además `Cancelled`, `Expired`) |
| `Visitante` / `Administrador` | `Visitor` / `Administrator` |
| `Adulto`, `Niño`, `Adulto mayor` | Tipos de entrada por museo (`ticketTypeId`) |

Un carrito representa una única sesión de visita y permite combinar sus tipos de entrada.

## Stripe Checkout en pruebas

Stripe está desactivado hasta configurar secretos locales. Nunca copies claves en archivos versionados:

```powershell
dotnet user-secrets set "Stripe:Enabled" "true" --project backend-riku/src/Riku.Api
dotnet user-secrets set "Stripe:SecretKey" "sk_test_<tu_clave>" --project backend-riku/src/Riku.Api
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_<tu_firma>" --project backend-riku/src/Riku.Api
stripe listen --forward-to http://localhost:5181/api/payments/stripe/webhook
```

El webhook firmado confirma la reserva. La URL de retorno solo consulta el estado, por lo que cerrar o alterar el navegador no puede emitir entradas.

## Acceso con Google

Google Identity Services se inicializa en la SPA con el Client ID que la API expone desde su configuración local. La API valida firma, audiencia, emisor y vencimiento del ID token antes de crear o iniciar una cuenta visitante. El Client ID no es un secreto, pero se conserva en Secret Manager para no duplicar configuración entre frontend y backend:

```powershell
dotnet user-secrets set "Google:ClientId" "<tu_client_id>.apps.googleusercontent.com" --project backend-riku/src/Riku.Api
```

No se guarda un secreto de cliente en React ni se acepta un correo o un ID de usuario enviados por el navegador como prueba de identidad.

## Seguridad

- Contraseñas con PBKDF2 (`PasswordHasher` de ASP.NET Core Identity).
- Tokens JWT HS256 con emisor, audiencia y vigencia validados. Un token se rechaza si la cuenta se desactiva o sus roles cambian.
- Rate limiting por IP, CORS restringido, `ProblemDetails` sin detalles internos y cabeceras `nosniff`, `X-Frame-Options` y `Referrer-Policy`.
- Los secretos solo se leen de variables de entorno o secretos de usuario.
