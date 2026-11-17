# Base de datos de Riku

## Propósito

Riku utilizará una única base de datos SQL Server compartida por los módulos del monolito. El modelo cubre identidad, catálogo de museos, disponibilidad, reservas, pagos simulados, emisión de entradas y auditoría.

Los nombres físicos se mantienen en inglés para conservar consistencia con las entidades de .NET. Las fechas se almacenarán en UTC con `datetime2`, los identificadores utilizarán `uniqueidentifier` y los importes utilizarán `decimal(10,2)`.

## Diagrama entidad-relación

```mermaid
erDiagram
    USERS {
        uniqueidentifier Id PK
        nvarchar Email UK
        nvarchar PasswordHash
        nvarchar FirstName
        nvarchar LastName
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    ROLES {
        uniqueidentifier Id PK
        nvarchar Name UK
        nvarchar Description
    }

    USER_ROLES {
        uniqueidentifier UserId PK,FK
        uniqueidentifier RoleId PK,FK
        datetime2 AssignedAt
    }

    MUSEUMS {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar Slug UK
        nvarchar MuseumType
        nvarchar Description
        nvarchar Address
        nvarchar District
        nvarchar City
        decimal Latitude
        decimal Longitude
        bit IsActive
        datetime2 CreatedAt
    }

    MUSEUM_IMAGES {
        uniqueidentifier Id PK
        uniqueidentifier MuseumId FK
        nvarchar Url
        nvarchar AltText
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
        nvarchar Status
        rowversion RowVersion
    }

    TICKET_TYPES {
        uniqueidentifier Id PK
        uniqueidentifier MuseumId FK
        nvarchar Name
        nvarchar Description
        smallint MinAge
        smallint MaxAge
        bit IsActive
    }

    TICKET_PRICES {
        uniqueidentifier Id PK
        uniqueidentifier TicketTypeId FK
        decimal Amount
        char Currency
        date ValidFrom
        date ValidTo
        bit IsActive
    }

    RESERVATIONS {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        uniqueidentifier VisitSessionId FK
        nvarchar Code UK
        nvarchar Status
        decimal TotalAmount
        char Currency
        datetime2 ExpiresAt
        datetime2 CreatedAt
        datetime2 ConfirmedAt
        rowversion RowVersion
    }

    RESERVATION_ITEMS {
        uniqueidentifier Id PK
        uniqueidentifier ReservationId FK
        uniqueidentifier TicketTypeId FK
        smallint Quantity
        decimal UnitPrice
        decimal Subtotal
    }

    PAYMENTS {
        uniqueidentifier Id PK
        uniqueidentifier ReservationId FK,UK
        nvarchar Method
        nvarchar Status
        decimal Amount
        char Currency
        nvarchar Reference UK
        datetime2 PaidAt
        datetime2 CreatedAt
    }

    TICKETS {
        uniqueidentifier Id PK
        uniqueidentifier ReservationItemId FK
        nvarchar Code UK
        nvarchar Status
        datetime2 IssuedAt
        datetime2 UsedAt
    }

    TICKET_SCANS {
        uniqueidentifier Id PK
        uniqueidentifier TicketId FK
        uniqueidentifier ScannedByUserId FK
        nvarchar Result
        datetime2 ScannedAt
        nvarchar Notes
    }

    AUDIT_LOGS {
        bigint Id PK
        uniqueidentifier UserId FK
        nvarchar EntityName
        nvarchar EntityId
        nvarchar Action
        nvarchar OldValues
        nvarchar NewValues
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

Para más detalles, verlo en el [diagrama interactivo de la base de datos](docs/diagrams/database/riku-erd.html).

## Tablas por módulo

### Identity

| Tabla | Responsabilidad |
|---|---|
| `Users` | Credenciales, identidad y estado de la cuenta. El correo es único. |
| `Roles` | Catálogo de roles. Inicialmente contiene `Visitor` y `Administrator`. |
| `UserRoles` | Tabla puente que materializa la relación muchos a muchos entre usuarios y roles. |

No se crearán tablas separadas para visitantes y administradores. Ambos son usuarios y sus permisos se determinan mediante roles.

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

El precio vigente se selecciona por `ValidFrom` y `ValidTo`. Un precio de `0.00` representa una entrada gratuita. El valor aplicado también se copia en `ReservationItems.UnitPrice`, evitando que un cambio posterior modifique una reserva existente.

### Reservations

| Tabla | Responsabilidad |
|---|---|
| `Reservations` | Cabecera de la operación, usuario, sesión, estado, total y vencimiento. |
| `ReservationItems` | Cantidades y precio congelado por tipo de entrada. |
| `Payments` | Resultado del pago simulado. Existe como máximo uno por reserva. |

Estados previstos para `Reservations`: `Pending`, `Confirmed`, `Expired` y `Cancelled`. Estados previstos para `Payments`: `Pending`, `Approved`, `Rejected` y `NotRequired`.

Una reserva gratuita puede confirmarse sin una fila en `Payments`. Para una reserva pagada, los boletos solo se emiten después de aprobar el pago simulado.

### Ticketing y Administration

| Tabla | Responsabilidad |
|---|---|
| `Tickets` | Entrada individual con código único y estado de uso. |
| `TicketScans` | Historial de intentos de validación realizados por un administrador. |
| `AuditLogs` | Registro de operaciones administrativas relevantes. |

Estados previstos para `Tickets`: `Valid`, `Used`, `Cancelled` y `Expired`. No se elimina el historial de escaneos aunque un boleto cambie de estado.

## Cardinalidades

| Tipo | Relación | Regla |
|---|---|---|
| Muchos a muchos | `Users` ↔ `Roles` | Se resuelve mediante `UserRoles`. |
| Uno a uno opcional | `Reservations` → `Payments` | Una reserva admite cero o un pago simulado. `Payments.ReservationId` es único. |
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
- Restricciones `CHECK`: importes no negativos, cantidades mayores que cero, `ReservedCapacity` entre cero y `Capacity`, y rangos de fechas y horas válidos.
- `rowversion` en `VisitSessions` y `Reservations` permitirá detectar actualizaciones concurrentes.

## Consistencia de cupos

La creación de una reserva y el incremento de `ReservedCapacity` ocurrirán en una misma transacción. EF Core comprobará `RowVersion`; si otra operación consume el último cupo, la segunda reserva deberá responder con conflicto y solicitar al usuario que actualice la disponibilidad.

Las reservas `Pending` tendrán `ExpiresAt`. Cuando expiren, el sistema cambiará su estado a `Expired` y devolverá sus cupos. Esta operación se implementará posteriormente mediante un proceso en segundo plano dentro del mismo monolito.

