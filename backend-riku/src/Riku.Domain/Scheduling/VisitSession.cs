using Riku.Domain.Common;

namespace Riku.Domain.Scheduling;

public enum VisitSessionStatus
{
    Open,
    Closed,
    Cancelled
}

/// <summary>Sesión comprable de un museo. Fecha y horas son locales del museo.</summary>
public sealed class VisitSession
{
    public const int MaxCapacity = 10_000;

    private VisitSession()
    {
    }

    public Guid Id { get; private set; }
    public Guid MuseumId { get; private set; }
    public DateOnly VisitDate { get; private set; }
    public TimeOnly StartsAt { get; private set; }
    public TimeOnly EndsAt { get; private set; }
    public int Capacity { get; private set; }
    public int ReservedCapacity { get; private set; }
    public VisitSessionStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public int AvailableCapacity => Math.Max(0, Capacity - ReservedCapacity);

    public DateTime StartsAtLocal => VisitDate.ToDateTime(StartsAt);

    public static Result<VisitSession> Create(Guid museumId, DateOnly visitDate, TimeOnly startsAt, TimeOnly endsAt, int capacity)
    {
        var validation = Validate(startsAt, endsAt, capacity, 0);
        if (validation.IsFailure)
        {
            return validation.Error!;
        }

        return new VisitSession
        {
            Id = Guid.NewGuid(),
            MuseumId = museumId,
            VisitDate = visitDate,
            StartsAt = startsAt,
            EndsAt = endsAt,
            Capacity = capacity,
            ReservedCapacity = 0,
            Status = VisitSessionStatus.Open
        };
    }

    public Result Update(DateOnly visitDate, TimeOnly startsAt, TimeOnly endsAt, int capacity)
    {
        var validation = Validate(startsAt, endsAt, capacity, ReservedCapacity);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (ReservedCapacity > 0 && (visitDate != VisitDate || startsAt != StartsAt))
        {
            return Error.Conflict("session.has_reservations", "No se puede mover una sesión que ya tiene entradas reservadas.");
        }

        VisitDate = visitDate;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Capacity = capacity;
        return Result.Success();
    }

    public Result ChangeStatus(VisitSessionStatus status)
    {
        if (Status == VisitSessionStatus.Cancelled && status != VisitSessionStatus.Cancelled)
        {
            return Error.Conflict("session.cancelled", "Una sesión cancelada no puede reabrirse.");
        }

        Status = status;
        return Result.Success();
    }

    public bool HasStarted(DateTime localNow) => localNow >= StartsAtLocal;

    public Result Reserve(int quantity, DateTime localNow)
    {
        if (quantity <= 0)
        {
            return Error.Validation("session.invalid_quantity", "La cantidad debe ser mayor que cero.");
        }

        if (Status != VisitSessionStatus.Open)
        {
            return Error.Conflict("session.not_open", "La sesión no está disponible para reservas.");
        }

        if (HasStarted(localNow))
        {
            return Error.Conflict("session.started", "La sesión ya comenzó o finalizó.");
        }

        if (quantity > AvailableCapacity)
        {
            return Error.Conflict("session.insufficient_capacity", $"Solo quedan {AvailableCapacity} cupos disponibles para esta sesión.");
        }

        ReservedCapacity += quantity;
        return Result.Success();
    }

    public void Release(int quantity)
    {
        ReservedCapacity = Math.Max(0, ReservedCapacity - Math.Max(0, quantity));
    }

    private static Result Validate(TimeOnly startsAt, TimeOnly endsAt, int capacity, int reserved)
    {
        if (endsAt <= startsAt)
        {
            return Error.Validation("session.invalid_time_range", "La hora de fin debe ser posterior a la hora de inicio.");
        }

        if (capacity is <= 0 or > MaxCapacity)
        {
            return Error.Validation("session.invalid_capacity", $"La capacidad debe estar entre 1 y {MaxCapacity}.");
        }

        if (capacity < reserved)
        {
            return Error.Conflict("session.capacity_below_reserved", $"La capacidad no puede ser menor a los {reserved} cupos ya reservados.");
        }

        return Result.Success();
    }
}
