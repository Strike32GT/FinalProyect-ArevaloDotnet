namespace Riku.Domain.Ticketing;

public enum TicketStatus
{
    Valid,
    Used,
    Cancelled,
    Expired
}

public enum TicketScanResult
{
    Accepted,
    AlreadyUsed,
    Cancelled,
    Expired,
    NotForToday
}

/// <summary>Entrada individual. Se emite una por cada unidad de un detalle de reserva.</summary>
public sealed class Ticket
{
    private readonly List<TicketScan> _scans = [];

    private Ticket()
    {
    }

    public Guid Id { get; private set; }
    public Guid ReservationItemId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public TicketStatus Status { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public DateTime? UsedAt { get; private set; }

    public IReadOnlyCollection<TicketScan> Scans => _scans;

    public static Ticket Issue(Guid reservationItemId, string code, DateTime utcNow) => new()
    {
        Id = Guid.NewGuid(),
        ReservationItemId = reservationItemId,
        Code = code,
        Status = TicketStatus.Valid,
        IssuedAt = utcNow
    };

    /// <summary>
    /// Valida la entrada en el acceso del museo y conserva el intento en el historial,
    /// incluso cuando la validación es rechazada.
    /// </summary>
    public TicketScan Validate(DateOnly visitDate, DateOnly localToday, bool requireVisitDate, Guid scannedByUserId, DateTime utcNow, string? notes)
    {
        if (Status == TicketStatus.Valid && visitDate < localToday)
        {
            Status = TicketStatus.Expired;
        }

        var result = Status switch
        {
            TicketStatus.Used => TicketScanResult.AlreadyUsed,
            TicketStatus.Cancelled => TicketScanResult.Cancelled,
            TicketStatus.Expired => TicketScanResult.Expired,
            _ when requireVisitDate && visitDate != localToday => TicketScanResult.NotForToday,
            _ => TicketScanResult.Accepted
        };

        if (result == TicketScanResult.Accepted)
        {
            Status = TicketStatus.Used;
            UsedAt = utcNow;
        }

        var scan = new TicketScan(Id, scannedByUserId, result, utcNow, string.IsNullOrWhiteSpace(notes) ? null : notes.Trim());
        _scans.Add(scan);
        return scan;
    }

    public void Cancel()
    {
        if (Status == TicketStatus.Valid)
        {
            Status = TicketStatus.Cancelled;
        }
    }
}

public sealed class TicketScan
{
    private TicketScan()
    {
    }

    internal TicketScan(Guid ticketId, Guid scannedByUserId, TicketScanResult result, DateTime scannedAt, string? notes)
    {
        Id = Guid.NewGuid();
        TicketId = ticketId;
        ScannedByUserId = scannedByUserId;
        Result = result;
        ScannedAt = scannedAt;
        Notes = notes;
    }

    public Guid Id { get; private set; }
    public Guid TicketId { get; private set; }
    public Guid ScannedByUserId { get; private set; }
    public TicketScanResult Result { get; private set; }
    public DateTime ScannedAt { get; private set; }
    public string? Notes { get; private set; }
}
