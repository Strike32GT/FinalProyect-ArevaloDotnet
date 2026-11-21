using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Riku.Api.Http;
using Riku.Application.Administration;
using Riku.Application.Common;
using Riku.Application.Ticketing;

namespace Riku.Api.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
[Tags("Ticketing")]
public sealed class TicketsController(TicketService tickets) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<ActionResult<PagedResult<TicketDto>>> Mine([FromQuery] TicketQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await tickets.ListMineAsync(query, cancellationToken));

    [HttpGet("{code}")]
    public async Task<ActionResult<TicketDto>> GetByCode(string code, CancellationToken cancellationToken) =>
        this.ToActionResult(await tickets.GetByCodeAsync(code, cancellationToken));
}

[ApiController]
[Route("api/admin/tickets")]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Tags("Administration")]
public sealed class AdminTicketsController(TicketService tickets) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<TicketDto>> List([FromQuery] TicketQuery query, CancellationToken cancellationToken) =>
        tickets.ListForAdminAsync(query, cancellationToken);

    /// <summary>Valida un código en el acceso. Siempre registra el intento en TicketScans.</summary>
    [HttpPost("validate")]
    public async Task<ActionResult<TicketValidationDto>> Validate(ValidateTicketRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await tickets.ValidateAsync(request, cancellationToken));

    [HttpGet("{code}/scans")]
    public async Task<ActionResult<IReadOnlyList<TicketScanDto>>> Scans(string code, CancellationToken cancellationToken) =>
        this.ToActionResult(await tickets.ListScansAsync(code, cancellationToken));
}

[ApiController]
[Route("api/admin")]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Tags("Administration")]
public sealed class AdminDashboardController(AdministrationService administration) : ControllerBase
{
    [HttpGet("dashboard")]
    public Task<DashboardDto> Dashboard(CancellationToken cancellationToken) =>
        administration.GetDashboardAsync(cancellationToken);

    [HttpGet("audit-logs")]
    public Task<PagedResult<AuditLogDto>> AuditLogs([FromQuery] AuditLogQuery query, CancellationToken cancellationToken) =>
        administration.ListAuditLogsAsync(query, cancellationToken);
}
