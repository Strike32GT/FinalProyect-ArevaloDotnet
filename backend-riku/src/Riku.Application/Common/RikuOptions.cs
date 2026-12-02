namespace Riku.Application.Common;

public sealed class ReservationOptions
{
    public const string SectionName = "Reservations";

    /// <summary>Minutos que una reserva con importe permanece pendiente antes de vencer.</summary>
    public int PendingMinutes { get; set; } = 30;

    /// <summary>Intervalo del proceso que expira reservas y devuelve cupos.</summary>
    public int ExpirationIntervalSeconds { get; set; } = 60;

    public bool ExpirationWorkerEnabled { get; set; } = true;
}

/// <summary>Configuración de Stripe Checkout. Las claves solo se leen desde secretos locales o variables seguras.</summary>
public sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    public bool Enabled { get; set; }
    public string SecretKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
}

public sealed class TicketingOptions
{
    public const string SectionName = "Ticketing";

    /// <summary>Si es verdadero, una entrada solo se acepta el mismo día de la visita.</summary>
    public bool RequireVisitDate { get; set; } = true;
}
