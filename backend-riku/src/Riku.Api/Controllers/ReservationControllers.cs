using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Riku.Api.Http;
using Riku.Application.Common;
using Riku.Application.Reservations;

namespace Riku.Api.Controllers;

[ApiController]
[Route("api/reservations")]
[Authorize]
[Tags("Reservations")]
public sealed class ReservationsController(ReservationService reservations) : ControllerBase
{
    /// <summary>
    /// Crea una reserva para una sesión. Descuenta cupos en la misma transacción.
    /// Si el total es 0 se confirma y emite boletos de inmediato; si no, queda Pending hasta pagar.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<ReservationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservationDto>> Create(CreateReservationRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(await reservations.CreateAsync(request, cancellationToken), nameof(Get), reservation => new { id = reservation.Id });

    [HttpGet("mine")]
    public async Task<ActionResult<PagedResult<ReservationDto>>> Mine([FromQuery] ReservationQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.ListMineAsync(query, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReservationDto>> Get(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.GetAsync(id, cancellationToken));

    [HttpGet("payment-methods")]
    public ActionResult<PaymentMethodsDto> PaymentMethods() => Ok(reservations.GetPaymentMethods());

    /// <summary>Pago Yape simulado. Con <c>simulateRejection</c> se prueba un rechazo.</summary>
    [HttpPost("{id:guid}/payments")]
    public async Task<ActionResult<ReservationDto>> Pay(Guid id, PayReservationRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.PayAsync(id, request, cancellationToken));

    /// <summary>Crea una sesión alojada de Stripe para una reserva pendiente.</summary>
    [HttpPost("{id:guid}/stripe-checkout")]
    public async Task<ActionResult<StripeCheckoutDto>> StartStripeCheckout(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.BeginStripeCheckoutAsync(id, cancellationToken));

    /// <summary>Cancela la reserva, devuelve los cupos y anula boletos vigentes.</summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ReservationDto>> Cancel(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.CancelAsync(id, cancellationToken));
}

[ApiController]
[Route("api/payments/stripe")]
[AllowAnonymous]
[Tags("Payments")]
public sealed class StripeWebhookController(
    IStripeCheckoutGateway stripe,
    ReservationService reservations,
    ILogger<StripeWebhookController> logger) : ControllerBase
{
    /// <summary>Recibe eventos firmados de Stripe. El navegador no puede confirmar pagos por esta ruta.</summary>
    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);
        var signature = Request.Headers["Stripe-Signature"].ToString();

        if (!stripe.TryReadCompletedEvent(payload, signature, out var reservationId, out var reference))
        {
            return BadRequest();
        }

        // Los eventos no relacionados con un pago completado se aceptan para que Stripe no los reintente.
        if (reservationId == Guid.Empty)
        {
            return Ok();
        }

        var result = await reservations.ConfirmStripePaymentAsync(reservationId, reference, cancellationToken);
        if (result.IsFailure)
        {
            // Un evento puede llegar duplicado o tarde; se conserva para auditoría, sin inducir reintentos infinitos.
            logger.LogWarning("Stripe no confirmó la reserva {ReservationId}: {Code}.", reservationId, result.Error!.Code);
        }

        return Ok();
    }
}

[ApiController]
[Route("api/admin/reservations")]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Tags("Administration")]
public sealed class AdminReservationsController(ReservationService reservations) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<ReservationDto>> List([FromQuery] ReservationQuery query, CancellationToken cancellationToken) =>
        reservations.ListForAdminAsync(query, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReservationDto>> Get(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.GetAsync(id, cancellationToken));

    /// <summary>Confirma manualmente una reserva pendiente (pago recibido fuera de línea).</summary>
    [HttpPost("{id:guid}/confirm")]
    public async Task<ActionResult<ReservationDto>> Confirm(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.ConfirmManuallyAsync(id, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ReservationDto>> Cancel(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.CancelAsync(id, cancellationToken));
}
