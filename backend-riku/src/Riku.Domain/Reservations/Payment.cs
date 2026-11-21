namespace Riku.Domain.Reservations;

public enum PaymentStatus
{
    Pending,
    Approved,
    Rejected,
    NotRequired
}

public static class PaymentMethods
{
    public const string Card = "Card";
    public const string Yape = "Yape";
    public const string Plin = "Plin";
    public const string Manual = "Manual";

    public static readonly IReadOnlyList<string> All = [Card, Yape, Plin, Manual];
}

/// <summary>Resultado del pago simulado. Existe como máximo uno por reserva.</summary>
public sealed class Payment
{
    private Payment()
    {
    }

    internal Payment(Guid reservationId, string method, decimal amount, string currency, string reference, DateTime utcNow)
    {
        Id = Guid.NewGuid();
        ReservationId = reservationId;
        Method = method;
        Status = PaymentStatus.Pending;
        Amount = amount;
        Currency = currency;
        Reference = reference;
        CreatedAt = utcNow;
    }

    public Guid Id { get; private set; }
    public Guid ReservationId { get; private set; }
    public string Method { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string Reference { get; private set; } = string.Empty;
    public DateTime? PaidAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    internal void Approve(DateTime utcNow)
    {
        Status = PaymentStatus.Approved;
        PaidAt = utcNow;
    }

    internal void Reject() => Status = PaymentStatus.Rejected;

    internal void Retry(string method, string reference)
    {
        Method = method;
        Reference = reference;
        Status = PaymentStatus.Pending;
    }
}
