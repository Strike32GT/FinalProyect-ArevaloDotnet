# Patrones de diseño de Riku

## Patrón estructural principal

El backend seguirá el flujo **Controller–Service–Repository**, organizado dentro de los módulos del monolito.

```mermaid
flowchart LR
    React[React: página o feature]
    Controller[Controller ASP.NET Core]
    Service[Application Service]
    EF[EF Core: Repository + Unit of Work]
    Sql[(SQL Server)]

    React -->|HTTP + DTO| Controller
    Controller -->|Command o solicitud| Service
    Service -->|Consultas y cambios| EF
    EF -->|SQL parametrizado| Sql
```

### Controller

Responsabilidades:

- Recibir y validar el contrato HTTP.
- Aplicar autenticación y autorización.
- Convertir la solicitud en un DTO o comando de aplicación.
- Traducir el resultado a un código HTTP y `ProblemDetails` cuando corresponda.

No calcula precios, cupos, totales ni estados de reserva.

### Service

El servicio de aplicación representa un caso de uso, por ejemplo `CreateReservation`, `ConfirmPayment` o `ValidateTicket`.

Responsabilidades:

- Coordinar entidades y reglas del dominio.
- Delimitar la transacción.
- Consultar y persistir mediante EF Core.
- Devolver resultados definidos sin depender de detalles HTTP.

Los servicios deben permanecer pequeños y asociados a un caso de uso o capacidad concreta.

### Repository y Unit of Work

`DbSet<TEntity>` y `DbContext` ya implementan las responsabilidades de Repository y Unit of Work. Riku no agregará un `IGenericRepository<T>` que replique `Add`, `Update`, `Find` o `Remove`.

Se crean consultas o interfaces específicas solamente cuando aportan lenguaje del dominio, reutilización real o aislamiento de una integración. En la implementación existen `IRikuDbContext` (expone los `DbSet` y `SaveChangesAsync`), `ICurrentUser`, `IClock`, `ICodeGenerator`, `IPasswordHasher` e `ITokenService`.

### Contratos entre módulos

Un módulo no modifica las entidades de otro. La colaboración ocurre dentro del proceso mediante contratos de aplicación:

| Contrato | Propietario | Consumidor | Propósito |
|---|---|---|---|
| `ISessionBookingService` | Scheduling | Reservations | Resolver precios vigentes, descontar y devolver cupos de una sesión. |
| `IReservationEventHandler` | Reservations (define) | Ticketing (implementa con `TicketIssuer`) | Emitir boletos al confirmar y anularlos al cancelar. |
| `AuditInterceptor` | Administration (Infrastructure) | Todos | Registrar en `AuditLogs` los cambios realizados por administradores. |

Todas las modificaciones de una operación se confirman con un único `SaveChangesAsync`, por lo que reserva, cupo, pago y boletos quedan en la misma transacción.

## Patrones complementarios

### Dependency Injection

ASP.NET Core registrará controllers, servicios de aplicación, `DbContext` y adaptadores con el contenedor integrado. Las dependencias se recibirán por constructor y el ciclo de vida se elegirá explícitamente:

- `DbContext` y servicios por solicitud: `Scoped`.
- Servicios sin estado y económicos: `Transient` cuando sea necesario.
- Configuración inmutable o cachés seguros: `Singleton` únicamente cuando corresponda.

### DTO

Los contratos HTTP no expondrán directamente entidades de EF Core. Los DTO permiten:

- Controlar qué datos entran y salen.
- Evitar referencias circulares y sobreexposición.
- Evolucionar API y persistencia de forma independiente.
- Aplicar validaciones orientadas al caso de uso.

### Strategy para pagos

El módulo Reservations depende de `IPaymentStrategy`. La implementación actual es `SimulatedPaymentStrategy`, que aprueba la operación salvo que el cliente envíe `simulateRejection: true`, sin conectarse a una pasarela real ni recibir datos de tarjetas.

Yape conserva esta estrategia de simulación. Stripe Checkout se implementa como un adaptador de infraestructura asíncrono: el caso de uso crea la sesión alojada, pero solo el webhook firmado confirma la reserva. Así no se almacenan datos de tarjeta ni se delega la autorización al navegador.

### Result

Los casos de uso devuelven `Result` o `Result<T>` (`Riku.Domain.Common`) con un `Error` tipado (`Validation`, `NotFound`, `Conflict`, `Forbidden`, `Unauthorized`) para errores esperados como cupo insuficiente, reserva vencida o boleto ya utilizado. La API los traduce a `ProblemDetails` con el código del error (`code`). Las excepciones se reservan para fallas inesperadas y las maneja `GlobalExceptionHandler`.

### Optimistic Concurrency

`VisitSessions` y `Reservations` utilizan `rowversion`, y `Tickets.Status` es token de concurrencia. EF Core detecta modificaciones concurrentes; la creación de reservas reintenta hasta tres veces y luego responde con un conflicto controlado, evitando la sobreventa de cupos.

### Background Service

`ReservationExpirationWorker` (`BackgroundService` con `PeriodicTimer`) vence reservas pendientes dentro del mismo proceso. Cada ciclo crea su propio scope de DI y reutiliza el caso de uso `ReservationService.ExpireDueAsync`.

## Organización del frontend

React seguirá composición de componentes y organización por funcionalidades:

```text
frontend-riku/src/
├── app/                    # Router, providers y configuración global
├── features/
│   ├── auth/
│   ├── museums/
│   ├── reservations/
│   ├── tickets/
│   └── administration/
├── components/             # Componentes compartidos de interfaz
├── hooks/                  # Hooks realmente reutilizables
├── api/                    # Cliente HTTP y contratos
└── assets/
```

Cada feature contendrá sus componentes, tipos, validaciones y llamadas específicas. Un componente presentacional no realizará directamente reglas de precios o disponibilidad: consumirá los datos calculados por el backend.

## Aplicación por módulo

| Módulo | Controller o endpoint | Servicio o caso de uso | Persistencia principal |
|---|---|---|---|
| Identity | Registro, login y perfil | Crear usuario, autenticar y asignar rol | `Users`, `Roles`, `UserRoles` |
| Catalog | Consulta y administración de museos | Publicar, editar y listar museos | `Museums`, imágenes y horarios |
| Scheduling | Disponibilidad y tarifas | Programar sesión y resolver precio vigente | Sesiones, tipos y precios |
| Reservations | Reserva, Stripe de prueba y Yape simulado | Crear, confirmar, cancelar y expirar | Reservas, detalles y pagos |
| Ticketing | Consulta y validación | Emitir y validar boleto | Entradas y escaneos |
| Administration | Panel administrativo | Consultas operativas y auditoría | `AuditLogs` y proyecciones |

## Reglas que se evitarán

- Controllers con lógica de negocio.
- Componentes React que decidan el precio final.
- Repositorios genéricos que oculten EF Core sin aportar comportamiento.
- Acceso directo a tablas propiedad de otro módulo para modificar su estado.
- Clases `Utils` o `Helpers` como destino de lógica sin un propietario claro.
- Patrones agregados únicamente para aumentar el número de capas o archivos.

