using Riku.Domain.Common;

namespace Riku.Domain.Reservations;

public enum ReservationStatus
{
    Pending,
    Confirmed,
    Expired,
    Cancelled
}

public sealed record ReservationLine(Guid TicketTypeId, int Quantity, decimal UnitPrice);

public sealed class Reservation
{
    public const int MaxTicketsPerReservation = 20;

    private readonly List<ReservationItem> _items = [];

    private Reservation()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid VisitSessionId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public ReservationStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateTime? ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<ReservationItem> Items => _items;
    public Payment? Payment { get; private set; }

    public int TotalQuantity => _items.Sum(item => item.Quantity);
    public bool IsFree => TotalAmount == 0m;

    /// <summary>
    /// Crea la reserva con precios congelados. Una reserva gratuita se confirma de inmediato;
    /// una reserva con importe queda pendiente hasta el pago o el vencimiento.
    /// </summary>
    public static Result<Reservation> Create(
        Guid userId,
        Guid visitSessionId,
        string code,
        IReadOnlyCollection<ReservationLine> lines,
        string currency,
        DateTime utcNow,
        TimeSpan pendingWindow)
    {
        if (lines.Count == 0)
        {
            return Error.Validation("reservation.empty", "La reserva debe contener al menos un tipo de entrada.");
        }

        if (lines.Any(line => line.Quantity <= 0 || line.UnitPrice < 0))
        {
            return Error.Validation("reservation.invalid_line", "Las cantidades deben ser mayores que cero y los precios no negativos.");
        }

        var merged = lines
            .GroupBy(line => line.TicketTypeId)
            .Select(group => new ReservationLine(group.Key, group.Sum(line => line.Quantity), group.First().UnitPrice))
            .ToList();

        var totalQuantity = merged.Sum(line => line.Quantity);
        if (totalQuantity > MaxTicketsPerReservation)
        {
            return Error.Validation("reservation.too_many_tickets", $"Una reserva admite como máximo {MaxTicketsPerReservation} entradas.");
        }

        var reservation = new Reservation
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            VisitSessionId = visitSessionId,
            Code = code,
            Currency = currency,
            CreatedAt = utcNow,
            Status = ReservationStatus.Pending
        };

        foreach (var line in merged)
        {
            reservation._items.Add(new ReservationItem(reservation.Id, line.TicketTypeId, (short)line.Quantity, Math.Round(line.UnitPrice, 2)));
        }

        reservation.TotalAmount = reservation._items.Sum(item => item.Subtotal);

        if (reservation.IsFree)
        {
            reservation.Confirm(utcNow);
        }
        else
        {
            reservation.ExpiresAt = utcNow.Add(pendingWindow);
        }

        return reservation;
    }

    public bool IsExpired(DateTime utcNow) => Status == ReservationStatus.Pending && ExpiresAt is not null && ExpiresAt <= utcNow;

    /// <summary>Registra el resultado del pago simulado. Si se aprueba, confirma la reserva.</summary>
    public Result<Payment> RegisterPayment(string method, bool approved, string reference, DateTime utcNow)
    {
        if (Status != ReservationStatus.Pending)
        {
            return Error.Conflict("reservation.not_pending", "Solo se pueden pagar reservas pendientes.");
        }

        if (IsExpired(utcNow))
        {
            return Error.Conflict("reservation.expired", "La reserva venció. Vuelve a reservar para obtener cupos.");
        }

        if (Payment is null)
        {
            Payment = new Payment(Id, method, TotalAmount, Currency, reference, utcNow);
        }
        else if (Payment.Status == PaymentStatus.Approved)
        {
            return Error.Conflict("payment.already_approved", "La reserva ya tiene un pago aprobado.");
        }
        else
        {
            Payment.Retry(method, reference);
        }

        if (approved)
        {
            Payment.Approve(utcNow);
            Confirm(utcNow);
        }
        else
        {
            Payment.Reject();
        }

        return Payment;
    }

    public Result Cancel(DateTime utcNow)
    {
        if (Status is ReservationStatus.Cancelled or ReservationStatus.Expired)
        {
            return Error.Conflict("reservation.closed", "La reserva ya no está activa.");
        }

        Status = ReservationStatus.Cancelled;
        CancelledAt = utcNow;
        ExpiresAt = null;
        return Result.Success();
    }

    public bool Expire(DateTime utcNow)
    {
        if (!IsExpired(utcNow))
        {
            return false;
        }

        Status = ReservationStatus.Expired;
        return true;
    }

    private void Confirm(DateTime utcNow)
    {
        Status = ReservationStatus.Confirmed;
        ConfirmedAt = utcNow;
        ExpiresAt = null;
    }
}

public sealed class ReservationItem
{
    private ReservationItem()
    {
    }

    internal ReservationItem(Guid reservationId, Guid ticketTypeId, short quantity, decimal unitPrice)
    {
        Id = Guid.NewGuid();
        ReservationId = reservationId;
        TicketTypeId = ticketTypeId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Subtotal = unitPrice * quantity;
    }

    public Guid Id { get; private set; }
    public Guid ReservationId { get; private set; }
    public Guid TicketTypeId { get; private set; }
    public short Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Subtotal { get; private set; }
}
