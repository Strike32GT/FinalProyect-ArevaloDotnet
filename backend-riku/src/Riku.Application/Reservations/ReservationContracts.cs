using System.ComponentModel.DataAnnotations;
using Riku.Domain.Reservations;

namespace Riku.Application.Reservations;

public sealed record ReservationItemRequest([Required] Guid TicketTypeId, [Range(1, Reservation.MaxTicketsPerReservation)] int Quantity);

public sealed record CreateReservationRequest(
    [Required] Guid VisitSessionId,
    [Required, MinLength(1), MaxLength(10)] IReadOnlyList<ReservationItemRequest> Items);

public sealed record PayReservationRequest(
    [Required, MaxLength(30)] string Method,
    bool SimulateRejection = false);

public sealed record ReservationQuery(
    ReservationStatus? Status = null,
    Guid? MuseumId = null,
    Guid? VisitSessionId = null,
    string? Search = null,
    DateOnly? VisitFrom = null,
    DateOnly? VisitTo = null,
    int Page = 1,
    int PageSize = 20);

public sealed record ReservationItemDto(Guid Id, Guid TicketTypeId, string TicketTypeName, int Quantity, decimal UnitPrice, decimal Subtotal);

public sealed record PaymentDto(Guid Id, string Method, PaymentStatus Status, decimal Amount, string Currency, string Reference, DateTime? PaidAt, DateTime CreatedAt);

public sealed record ReservationVisitorDto(Guid UserId, string FullName, string Email);

public sealed record ReservationDto(
    Guid Id,
    string Code,
    ReservationStatus Status,
    Guid MuseumId,
    string MuseumName,
    Guid VisitSessionId,
    DateOnly VisitDate,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    int TotalQuantity,
    decimal TotalAmount,
    string Currency,
    PaymentStatus PaymentStatus,
    DateTime? ExpiresAt,
    DateTime CreatedAt,
    DateTime? ConfirmedAt,
    DateTime? CancelledAt,
    ReservationVisitorDto Visitor,
    IReadOnlyList<ReservationItemDto> Items,
    PaymentDto? Payment);

/// <summary>Datos que recibe la estrategia de pago. No incluye datos sensibles de tarjetas.</summary>
public sealed record PaymentRequest(Guid ReservationId, string ReservationCode, decimal Amount, string Currency, string Method, bool SimulateRejection);

public sealed record PaymentDecision(bool Approved, string Reference, string Message);

public sealed record PaymentMethodsDto(bool StripeAvailable, bool YapeAvailable = true);

public sealed record StripeCheckoutDto(Guid ReservationId, string CheckoutUrl, DateTime ExpiresAt);

public sealed record StripeCheckoutRequest(
    Guid ReservationId,
    string ReservationCode,
    decimal Amount,
    string Currency,
    string CustomerEmail,
    DateTime ExpiresAt);

public sealed record StripeCheckoutSession(string Url, string Reference);

/// <summary>Strategy de pago. La implementación del MVP es simulada.</summary>
public interface IPaymentStrategy
{
    Task<PaymentDecision> ProcessAsync(PaymentRequest request, CancellationToken cancellationToken);
}

/// <summary>Adaptador para Stripe Checkout. La infraestructura verifica las firmas antes de confirmar pagos.</summary>
public interface IStripeCheckoutGateway
{
    bool IsAvailable { get; }

    Task<StripeCheckoutSession> CreateAsync(StripeCheckoutRequest request, CancellationToken cancellationToken);

    bool TryReadCompletedEvent(string payload, string signature, out Guid reservationId, out string reference);
}

/// <summary>
/// Eventos internos que Reservations publica dentro del proceso. Ticketing reacciona emitiendo
/// o anulando boletos en la misma unidad de trabajo, sin depender de un broker.
/// </summary>
public interface IReservationEventHandler
{
    Task OnConfirmedAsync(Reservation reservation, CancellationToken cancellationToken);

    Task OnCancelledAsync(Reservation reservation, CancellationToken cancellationToken);
}
