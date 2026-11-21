using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Riku.Api.Http;
using Riku.Application.Common;
using Riku.Application.Scheduling;

namespace Riku.Api.Controllers;

[ApiController]
[Route("api/sessions")]
[AllowAnonymous]
[Tags("Scheduling")]
public sealed class SessionsController(SessionService sessions) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SessionDto>> Get(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await sessions.GetAsync(id, cancellationToken));
}

[ApiController]
[Route("api/admin/sessions")]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Tags("Administration")]
public sealed class AdminSessionsController(SessionService sessions) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<SessionDto>> List([FromQuery] SessionQuery query, CancellationToken cancellationToken) =>
        sessions.ListForAdminAsync(query, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SessionDto>> Get(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await sessions.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<SessionDto>> Create(CreateSessionRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(await sessions.CreateAsync(request, cancellationToken), nameof(Get), session => new { id = session.Id });

    /// <summary>Actualiza fecha, horario, capacidad y estado (Open, Closed o Cancelled).</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SessionDto>> Update(Guid id, UpdateSessionRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await sessions.UpdateAsync(id, request, cancellationToken));

    /// <summary>Elimina una sesión sin reservas. Si tiene reservas, responde 409.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await sessions.DeleteAsync(id, cancellationToken));
}

[ApiController]
[Route("api/admin/ticket-types")]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Tags("Administration")]
public sealed class AdminTicketTypesController(TicketTypeService ticketTypes) : ControllerBase
{
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TicketTypeDto>> Update(Guid id, UpdateTicketTypeRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await ticketTypes.UpdateAsync(id, request, cancellationToken));

    /// <summary>Registra una nueva tarifa. Una tarifa abierta anterior se cierra el día previo.</summary>
    [HttpPost("{id:guid}/prices")]
    public async Task<ActionResult<TicketTypeDto>> AddPrice(Guid id, AddTicketPriceRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await ticketTypes.AddPriceAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}/prices/{priceId:guid}")]
    public async Task<IActionResult> DeactivatePrice(Guid id, Guid priceId, CancellationToken cancellationToken) =>
        this.ToActionResult(await ticketTypes.DeactivatePriceAsync(id, priceId, cancellationToken));
}
