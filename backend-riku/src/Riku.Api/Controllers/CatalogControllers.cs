using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Riku.Api.Http;
using Riku.Application.Catalog;
using Riku.Application.Common;
using Riku.Application.Scheduling;

namespace Riku.Api.Controllers;

/// <summary>Catálogo público de museos, disponibilidad y tarifas.</summary>
[ApiController]
[Route("api/museums")]
[AllowAnonymous]
[Tags("Catalog")]
public sealed class MuseumsController(MuseumService museums, SessionService sessions, TicketTypeService ticketTypes) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<MuseumSummaryDto>> List([FromQuery] MuseumQuery query, CancellationToken cancellationToken) =>
        museums.ListAsync(query with { IsActive = null }, includeInactive: false, cancellationToken);

    [HttpGet("districts")]
    public Task<IReadOnlyList<string>> Districts(CancellationToken cancellationToken) =>
        museums.ListDistrictsAsync(cancellationToken);

    /// <summary>Detalle por identificador o slug.</summary>
    [HttpGet("{idOrSlug}")]
    public async Task<ActionResult<MuseumDetailDto>> Get(string idOrSlug, CancellationToken cancellationToken) =>
        this.ToActionResult(await museums.GetAsync(idOrSlug, includeInactive: false, cancellationToken));

    /// <summary>Sesiones futuras abiertas con cupos y precios por tipo de entrada.</summary>
    [HttpGet("{museumId:guid}/sessions")]
    [Tags("Scheduling")]
    public async Task<ActionResult<PagedResult<SessionDto>>> Sessions(Guid museumId, [FromQuery] SessionQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await sessions.ListAvailableAsync(museumId, query, cancellationToken));

    /// <summary>Tipos de entrada activos con el precio vigente para la fecha indicada (hoy por defecto).</summary>
    [HttpGet("{museumId:guid}/ticket-types")]
    [Tags("Scheduling")]
    public async Task<ActionResult<IReadOnlyList<TicketTypeDto>>> TicketTypes(Guid museumId, [FromQuery] DateOnly? date, CancellationToken cancellationToken) =>
        this.ToActionResult(await ticketTypes.ListAsync(museumId, date, includeInactive: false, cancellationToken));
}

[ApiController]
[Route("api/admin/museums")]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Tags("Administration")]
public sealed class AdminMuseumsController(MuseumService museums, TicketTypeService ticketTypes) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<MuseumSummaryDto>> List([FromQuery] MuseumQuery query, CancellationToken cancellationToken) =>
        museums.ListAsync(query, includeInactive: true, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MuseumDetailDto>> Get(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await museums.GetAsync(id.ToString(), includeInactive: true, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<MuseumDetailDto>> Create(MuseumUpsertRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(await museums.CreateAsync(request, cancellationToken), nameof(Get), museum => new { id = museum.Id });

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MuseumDetailDto>> Update(Guid id, MuseumUpsertRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await museums.UpdateAsync(id, request, cancellationToken));

    /// <summary>Desactiva el museo. Se conserva para no romper reservas ni boletos históricos.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await museums.DeactivateAsync(id, cancellationToken));

    [HttpPost("{id:guid}/images")]
    public async Task<ActionResult<MuseumDetailDto>> AddImage(Guid id, AddMuseumImageRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await museums.AddImageAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> RemoveImage(Guid id, Guid imageId, CancellationToken cancellationToken) =>
        this.ToActionResult(await museums.RemoveImageAsync(id, imageId, cancellationToken));

    /// <summary>Reemplaza el horario semanal informativo.</summary>
    [HttpPut("{id:guid}/opening-hours")]
    public async Task<ActionResult<MuseumDetailDto>> ReplaceOpeningHours(Guid id, ReplaceOpeningHoursRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await museums.ReplaceOpeningHoursAsync(id, request, cancellationToken));

    /// <summary>Tipos de entrada del museo, incluidos inactivos, con historial de precios.</summary>
    [HttpGet("{id:guid}/ticket-types")]
    public async Task<ActionResult<IReadOnlyList<TicketTypeDto>>> TicketTypes(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await ticketTypes.ListAsync(id, null, includeInactive: true, cancellationToken));

    [HttpPost("{id:guid}/ticket-types")]
    public async Task<ActionResult<TicketTypeDto>> CreateTicketType(Guid id, CreateTicketTypeRequest request, CancellationToken cancellationToken)
    {
        var result = await ticketTypes.CreateAsync(id, request, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.Problem(result.Error!);
    }
}
