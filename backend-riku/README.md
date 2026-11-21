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
│   ├── Riku.Infrastructure/       # DbContext, configuraciones, migraciones, JWT, pago simulado, procesos
│   └── Riku.Api/                  # controllers, autenticación, ProblemDetails, OpenAPI, health checks
└── tests/
    ├── Riku.UnitTests/            # reglas de dominio
    └── Riku.IntegrationTests/     # API completa contra SQL Server en Docker (Testcontainers)
```

Cada capa contiene carpetas por módulo. Los módulos colaboran dentro del proceso:

- `Reservations` pide cupos y precios a `Scheduling` mediante `ISessionBookingService`.
- `Ticketing` reacciona a `IReservationEventHandler` (reserva confirmada o cancelada) emitiendo o anulando boletos en la misma transacción.
- `Administration` registra cambios de administradores en `AuditLogs` con un interceptor de EF Core.

## Ejecutar en desarrollo

Requisitos: SDK .NET 10 y Docker.

```powershell
Copy-Item .env.example .env          # desde la raíz del repositorio; define MSSQL_SA_PASSWORD y JWT_SIGNING_KEY
docker compose up -d sqlserver
dotnet user-secrets set "ConnectionStrings:Riku" "Server=127.0.0.1,1433;Database=Riku;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=true" --project backend-riku/src/Riku.Api
dotnet run --project backend-riku/src/Riku.Api/Riku.Api.csproj
```

El perfil `http` aplica migraciones, carga los 8 museos de demostración con tarifas y sesiones, habilita CORS para `http://localhost:5173` y genera una clave JWT temporal. La documentación interactiva queda en `http://localhost:5181/scalar/v1` y el contrato en `/openapi/v1.json`.

Para crear un administrador local:

```powershell
dotnet user-secrets set "Database:AdminEmail" "admin@riku.local" --project backend-riku/src/Riku.Api
dotnet user-secrets set "Database:AdminPassword" "<contraseña de 12+ caracteres>" --project backend-riku/src/Riku.Api
```

## Producción con Docker Compose

```powershell
Copy-Item .env.example .env   # completar todos los secretos
docker compose up -d --build
docker compose ps             # ambos servicios deben estar "healthy"
```

- La API escucha en el puerto `8080` del contenedor (`API_PORT` en el host). Publícala detrás de un proxy inverso con TLS; `Http:UseForwardedHeaders` ya está activo en Compose.
- Las migraciones se aplican al iniciar (`APPLY_MIGRATIONS=true`). Puedes desactivarlo y usar `dotnet ef migrations bundle` si prefieres migrar en un paso separado del despliegue.
- El administrador inicial se crea una sola vez a partir de `ADMIN_EMAIL` y `ADMIN_PASSWORD`. Después puedes quitar la contraseña del `.env`.
- `SEED_DEMO_DATA=false` y `OPENAPI_ENABLED=false` son los valores recomendados en producción.
- SQL Server usa la edición `Express` por defecto (gratuita, límite de 10 GB). Para una base administrada, cambia `ConnectionStrings__Riku` y usa un login dedicado en lugar de `sa`.

## Configuración

| Clave | Descripción | Valor por defecto |
|---|---|---|
| `ConnectionStrings:Riku` | Cadena de SQL Server. | Obligatoria |
| `Jwt:SigningKey` | Clave HMAC de 32 bytes o más. | Obligatoria fuera de Development |
| `Jwt:AccessTokenMinutes` | Vigencia del token. | `60` |
| `Database:ApplyMigrationsOnStartup` | Migra al iniciar. | `false` |
| `Database:SeedDemoData` | Carga museos de demostración si la base está vacía. | `false` |
| `Database:AdminEmail` / `AdminPassword` | Administrador inicial. | Vacíos |
| `Riku:TimeZone` | Zona IANA para "hoy" y el inicio de sesiones. | `America/Lima` |
| `Reservations:PendingMinutes` | Minutos antes de vencer una reserva pendiente. | `15` |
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
| POST | `/api/reservations` | `{ visitSessionId, items: [{ ticketTypeId, quantity }] }`. |
| GET | `/api/reservations/mine?status` | Mis reservas. |
| GET | `/api/reservations/{id}` | Detalle propio. |
| POST | `/api/reservations/{id}/payments` | `{ method: "Card" \| "Yape" \| "Plin", simulateRejection? }`. |
| POST | `/api/reservations/{id}/cancel` | Cancela antes de la visita y devuelve cupos. |
| GET | `/api/tickets/mine?status&reservationId` | Mis entradas. |
| GET | `/api/tickets/{code}` | Detalle de una entrada propia. |

### Administrador

| Método | Ruta | Uso |
|---|---|---|
| GET | `/api/admin/dashboard` | Indicadores del panel. |
| GET | `/api/admin/audit-logs` | Auditoría filtrable. |
| GET/POST/PUT/DELETE | `/api/admin/users[/{id}]` | Usuarios y roles; DELETE desactiva. |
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

## Correspondencia con el frontend

El frontend usa valores en español; la API mantiene el contrato en inglés:

| Frontend | API |
|---|---|
| `Nacional` / `Privado` | `National` / `Private` |
| `Pendiente` / `Confirmada` / `Cancelada` | `Pending` / `Confirmed` / `Cancelled` (además `Expired`) |
| `Vigente` / `Usado` | `Valid` / `Used` (además `Cancelled`, `Expired`) |
| `Visitante` / `Administrador` | `Visitor` / `Administrator` |
| `Adulto`, `Niño`, `Adulto mayor` | Tipos de entrada por museo (`ticketTypeId`) |

Un carrito con varias sesiones genera una reserva por sesión.

## Seguridad

- Contraseñas con PBKDF2 (`PasswordHasher` de ASP.NET Core Identity).
- Tokens JWT HS256 con emisor, audiencia y vigencia validados. Un token se rechaza si la cuenta se desactiva o sus roles cambian.
- Rate limiting por IP, CORS restringido, `ProblemDetails` sin detalles internos y cabeceras `nosniff`, `X-Frame-Options` y `Referrer-Policy`.
- Los secretos solo se leen de variables de entorno o secretos de usuario.
