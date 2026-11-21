namespace Riku.Application.Common;

public sealed class ReservationOptions
{
    public const string SectionName = "Reservations";

    /// <summary>Minutos que una reserva con importe permanece pendiente antes de vencer.</summary>
    public int PendingMinutes { get; set; } = 15;

    /// <summary>Intervalo del proceso que expira reservas y devuelve cupos.</summary>
    public int ExpirationIntervalSeconds { get; set; } = 60;

    public bool ExpirationWorkerEnabled { get; set; } = true;
}

public sealed class TicketingOptions
{
    public const string SectionName = "Ticketing";

    /// <summary>Si es verdadero, una entrada solo se acepta el mismo día de la visita.</summary>
    public bool RequireVisitDate { get; set; } = true;
}
