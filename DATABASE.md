# Base de datos de Riku

## Propósito

Riku utiliza una única base de datos SQL Server compartida por los módulos del monolito. El modelo físico actual contiene **16 tablas** y cubre identidad, catálogo de museos, disponibilidad, reservas, pagos, emisión de entradas, auditoría y noticias editoriales.

Los nombres físicos se mantienen en inglés para conservar consistencia con las entidades de .NET. Las fechas se almacenarán en UTC con `datetime2`, los identificadores utilizarán `uniqueidentifier` y los importes utilizarán `decimal(10,2)`.

## Diagrama entidad-relación

```mermaid
erDiagram
    USERS {
        uniqueidentifier Id PK
        nvarchar_320 Email UK
        nvarchar_512 PasswordHash
        nvarchar_100 FirstName
        nvarchar_100 LastName
        nvarchar_2048 AvatarUrl
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    NEWS_ARTICLES {
        uniqueidentifier Id PK
        nvarchar_200 Title
        nvarchar_1200 Summary
        nvarchar_2048 ImageUrl
        datetime2 PublishedAt
        bit IsPublished
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    ROLES {
        uniqueidentifier Id PK
        nvarchar_50 Name UK
        nvarchar_250 Description
    }

    USER_ROLES {
        uniqueidentifier UserId PK,FK
        uniqueidentifier RoleId PK,FK
        datetime2 AssignedAt
    }

    MUSEUMS {
        uniqueidentifier Id PK
        nvarchar_200 Name
        nvarchar_220 Slug UK
        nvarchar_20 MuseumType
        nvarchar_max Description
        nvarchar_300 Address
        nvarchar_100 District
        nvarchar_100 City
        decimal_9_6 Latitude
        decimal_9_6 Longitude
        bit IsActive
        datetime2 CreatedAt
    }

    MUSEUM_IMAGES {
        uniqueidentifier Id PK
        uniqueidentifier MuseumId FK
        nvarchar_2048 Url
        nvarchar_250 AltText
        int DisplayOrder
        bit IsCover
    }

    OPENING_HOURS {
        uniqueidentifier Id PK
        uniqueidentifier MuseumId FK
        tinyint DayOfWeek
        time OpensAt
        time ClosesAt
        bit IsClosed
    }

    VISIT_SESSIONS {
        uniqueidentifier Id PK
        uniqueidentifier MuseumId FK
        date VisitDate
        time StartsAt
        time EndsAt
        int Capacity
        int ReservedCapacity
        nvarchar_20 Status
        rowversion RowVersion
    }

    TICKET_TYPES {
        uniqueidentifier Id PK
        uniqueidentifier MuseumId FK
        nvarchar_100 Name
        nvarchar_250 Description
        smallint MinAge
        smallint MaxAge
        bit IsActive
    }

    TICKET_PRICES {
        uniqueidentifier Id PK
        uniqueidentifier TicketTypeId FK
        decimal_10_2 Amount
        char_3 Currency
        date ValidFrom
        date ValidTo
        bit IsActive
    }

    RESERVATIONS {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        uniqueidentifier VisitSessionId FK
        nvarchar_32 Code UK
        nvarchar_20 Status
        decimal_10_2 TotalAmount
        char_3 Currency
        datetime2 ExpiresAt
        datetime2 CreatedAt
        datetime2 ConfirmedAt
        datetime2 CancelledAt
        rowversion RowVersion
    }

    RESERVATION_ITEMS {
        uniqueidentifier Id PK
        uniqueidentifier ReservationId FK
        uniqueidentifier TicketTypeId FK
        smallint Quantity
        decimal_10_2 UnitPrice
        decimal_10_2 Subtotal
    }

    PAYMENTS {
        uniqueidentifier Id PK
        uniqueidentifier ReservationId FK,UK
        nvarchar_30 Method
        nvarchar_20 Status
        decimal_10_2 Amount
        char_3 Currency
        nvarchar_100 Reference UK
        datetime2 PaidAt
        datetime2 CreatedAt
    }

    TICKETS {
        uniqueidentifier Id PK
        uniqueidentifier ReservationItemId FK
        nvarchar_80 Code UK
        nvarchar_20 Status
        datetime2 IssuedAt
        datetime2 UsedAt
    }

    TICKET_SCANS {
        uniqueidentifier Id PK
        uniqueidentifier TicketId FK
        uniqueidentifier ScannedByUserId FK
        nvarchar_20 Result
        datetime2 ScannedAt
        nvarchar_500 Notes
    }

    AUDIT_LOGS {
        bigint Id PK
        uniqueidentifier UserId FK
        nvarchar_100 EntityName
        nvarchar_100 EntityId
        nvarchar_50 Action
        nvarchar_max OldValues
        nvarchar_max NewValues
        datetime2 CreatedAt
    }

    USERS ||--o{ USER_ROLES : "tiene"
    ROLES ||--o{ USER_ROLES : "asigna"
    USERS ||--o{ RESERVATIONS : "realiza"
    USERS ||--o{ TICKET_SCANS : "valida como administrador"
    USERS o|--o{ AUDIT_LOGS : "origina"

    MUSEUMS ||--o{ MUSEUM_IMAGES : "publica"
    MUSEUMS ||--o{ OPENING_HOURS : "define"
    MUSEUMS ||--o{ VISIT_SESSIONS : "programa"
    MUSEUMS ||--o{ TICKET_TYPES : "ofrece"

    TICKET_TYPES ||--o{ TICKET_PRICES : "mantiene"
    TICKET_TYPES ||--o{ RESERVATION_ITEMS : "clasifica"
    VISIT_SESSIONS ||--o{ RESERVATIONS : "recibe"
    RESERVATIONS ||--|{ RESERVATION_ITEMS : "contiene"
    RESERVATIONS ||--o| PAYMENTS : "puede generar"
    RESERVATION_ITEMS ||--o{ TICKETS : "emite"
    TICKETS ||--o{ TICKET_SCANS : "registra"
```

> Mermaid reemplaza los paréntesis de los tipos por guiones bajos para conservar compatibilidad (`nvarchar_320` equivale a `nvarchar(320)`). Las columnas opcionales se detallan en las secciones siguientes y en el artefacto interactivo.

**Ver más detalles:** abre el [diagrama MER interactivo de Riku](docs/diagrams/database/riku-erd.html), que incluye tipos SQL exactos, nulabilidad, claves PK/FK/UK, dominios funcionales y vistas guiadas.

## Tablas por módulo

### Identity

| Tabla | Responsabilidad |
|---|---|
| `Users` | Credenciales, identidad, estado de la cuenta y `AvatarUrl` opcional obtenido tras validar el ID token de Google. El correo es único. |
| `Roles` | Catálogo de roles. Inicialmente contiene `Visitor` y `Administrator`. |
| `UserRoles` | Tabla puente que materializa la relación muchos a muchos entre usuarios y roles. |

No se crearán tablas separadas para visitantes y administradores. Ambos son usuarios y sus permisos se determinan mediante roles. La administración elimina físicamente las cuentas sin reservas ni validaciones; las cuentas con historial operativo no se pueden eliminar porque las claves foráneas protegen reservas, boletos y auditoría.

### Catalog

| Tabla | Responsabilidad |
|---|---|
| `Museums` | Información pública del museo y clasificación `National` o `Private`. |
| `MuseumImages` | Galería ordenada del museo y selección de portada. |
| `OpeningHours` | Horario habitual por día de la semana. |

`OpeningHours` describe el horario informativo habitual. La disponibilidad comprable se controla con `VisitSessions`.

### Scheduling

| Tabla | Responsabilidad |
|---|---|
| `VisitSessions` | Fecha, rango horario, capacidad y cupos reservados. |
| `TicketTypes` | Categorías como adulto, niño y adulto mayor. |
| `TicketPrices` | Historial de precios y periodos de vigencia para cada tipo de entrada. |

El precio vigente se selecciona por `ValidFrom` y `ValidTo`. Un precio de `0.00` representa una entrada gratuita. Los museos de tipo `National` siempre resuelven sus precios públicos y de reserva en `0.00`, aunque exista una tarifa administrativa histórica; aun así requieren sesión disponible y reserva. El valor aplicado también se copia en `ReservationItems.UnitPrice`, evitando que un cambio posterior modifique una reserva existente.

### Reservations

| Tabla | Responsabilidad |
|---|---|
| `Reservations` | Cabecera de la operación, usuario, sesión, estado, total y vencimiento. |
| `ReservationItems` | Cantidades y precio congelado por tipo de entrada. |
| `Payments` | Resultado de Stripe Checkout o Yape simulado. Existe como máximo uno por reserva. |

Estados de `Reservations`: `Pending`, `Confirmed`, `Expired` y `Cancelled`. Estados de `Payments`: `Pending`, `Approved`, `Rejected` y `NotRequired`.

`ExpiresAt` solo tiene valor mientras la reserva está `Pending`; `CancelledAt` registra el momento de la cancelación. Un pago rechazado puede reintentarse sobre la misma fila de `Payments`, conservando la regla de un pago por reserva.

Una reserva gratuita puede confirmarse sin una fila en `Payments`. Para una reserva pagada, los boletos solo se emiten después de aprobar Yape simulado o de recibir el webhook firmado de Stripe. `Payments.Reference` guarda la referencia externa de Stripe o la referencia simulada, sin almacenar tarjetas ni secretos.

### Ticketing y Administration

| Tabla | Responsabilidad |
|---|---|
| `Tickets` | Entrada individual con código único y estado de uso. |
| `TicketScans` | Historial de intentos de validación realizados por un administrador. |
| `AuditLogs` | Registro de operaciones administrativas relevantes. |
| `NewsArticles` | Contenido editorial administrable: título, resumen, imagen, fecha y estado de publicación. No tiene relaciones físicas. |

Estados de `Tickets`: `Valid`, `Used`, `Cancelled` y `Expired`. Resultados de `TicketScans`: `Accepted`, `AlreadyUsed`, `Cancelled`, `Expired` y `NotForToday`. No se elimina el historial de escaneos aunque un boleto cambie de estado.

## Cardinalidades

| Tipo | Relación | Regla |
|---|---|---|
| Muchos a muchos | `Users` ↔ `Roles` | Se resuelve mediante `UserRoles`. |
| Uno a uno opcional | `Reservations` → `Payments` | Una reserva admite cero o un resultado de pago. `Payments.ReservationId` es único. |
| Uno a muchos | `Users` → `Reservations` | Un visitante puede realizar varias reservas. |
| Uno a muchos | `Museums` → catálogo y disponibilidad | Un museo puede tener imágenes, horarios, sesiones y tipos de entrada. |
| Uno a muchos | `VisitSessions` → `Reservations` | Varias reservas pueden pertenecer a la misma sesión mientras exista capacidad. |
| Uno a muchos | `Reservations` → `ReservationItems` | Toda reserva contiene al menos un detalle. |
| Uno a muchos | `ReservationItems` → `Tickets` | Se genera un boleto por cada unidad reservada. |
| Uno a muchos | `Tickets` → `TicketScans` | Se conserva cada intento de validación. |

## Restricciones e índices

- Índices únicos: `Users.Email`, `Roles.Name`, `Museums.Slug`, `Reservations.Code`, `Tickets.Code` y `Payments.ReservationId`.
- Índice compuesto único en `UserRoles(UserId, RoleId)`.
- Índice compuesto único en `OpeningHours(MuseumId, DayOfWeek)`.
- Índice compuesto en `VisitSessions(MuseumId, VisitDate, StartsAt)`.
- Índice en `Reservations(UserId, CreatedAt)` para el historial del visitante.
- Índice en `Reservations(VisitSessionId, Status)` para calcular y consultar disponibilidad.
- Índice en `TicketPrices(TicketTypeId, ValidFrom, ValidTo)` para resolver precios vigentes.
- Índice compuesto único en `TicketTypes(MuseumId, Name)`.
- Índice en `Reservations(Status, ExpiresAt)` para el proceso que vence reservas pendientes.
- Índice en `TicketScans(TicketId, ScannedAt)` para el historial de validaciones.
- Restricciones `CHECK`: importes no negativos, cantidades mayores que cero, `ReservedCapacity` entre cero y `Capacity`, y rangos de fechas y horas válidos.
- `rowversion` en `VisitSessions` y `Reservations` detecta actualizaciones concurrentes. `Tickets.Status` actúa como token de concurrencia para que dos accesos no acepten la misma entrada.
- Columnas opcionales: `Users.AvatarUrl`, `Museums.Latitude/Longitude`, `OpeningHours.OpensAt/ClosesAt` (nulas si el día está cerrado), `TicketTypes.MinAge/MaxAge`, `TicketPrices.ValidTo` (vigencia abierta), `Reservations.ExpiresAt/ConfirmedAt/CancelledAt`, `Payments.PaidAt`, `Tickets.UsedAt`, `TicketScans.Notes` y `AuditLogs.UserId/OldValues/NewValues`.

## Implementación

El modelo está implementado con EF Core en `backend-riku/src/Riku.Infrastructure/Persistence/`:

- `Configurations/`: una clase `IEntityTypeConfiguration` por tabla, agrupadas por módulo.
- `Migrations/`: migración `InitialCreate` con tablas, índices, `CHECK` y los roles iniciales.
- Convenciones: enums como `nvarchar(20)`, `DayOfWeek` como `tinyint`, fechas `datetime2` leídas como UTC e importes `decimal(10,2)`.

## Consistencia de cupos

La creación de una reserva y el incremento de `ReservedCapacity` ocurren en un mismo `SaveChanges` (una transacción). EF Core comprueba `RowVersion`; si otra operación modificó la sesión, el caso de uso reintenta hasta tres veces con datos frescos y, si ya no hay cupo, responde `409 Conflict`. Las pruebas de integración verifican que 12 reservas simultáneas sobre 5 cupos confirman exactamente 5.

Las reservas `Pending` tienen `ExpiresAt` (30 minutos por defecto, `Reservations:PendingMinutes`). El proceso en segundo plano `ReservationExpirationWorker`, dentro del mismo monolito, cambia su estado a `Expired` y devuelve los cupos cada `Reservations:ExpirationIntervalSeconds`.

