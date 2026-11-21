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

    /// <summary>Pago simulado (Card, Yape o Plin). Con <c>simulateRejection</c> se prueba un rechazo.</summary>
    [HttpPost("{id:guid}/payments")]
    public async Task<ActionResult<ReservationDto>> Pay(Guid id, PayReservationRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.PayAsync(id, request, cancellationToken));

    /// <summary>Cancela la reserva, devuelve los cupos y anula boletos vigentes.</summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ReservationDto>> Cancel(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await reservations.CancelAsync(id, cancellationToken));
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
