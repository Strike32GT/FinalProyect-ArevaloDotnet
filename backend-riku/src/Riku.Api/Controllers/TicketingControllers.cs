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
public sealed class AdminDashboardController(AdministrationService administration, AnalyticsService analytics) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardAnalyticsDto>> Dashboard([FromQuery] int days = 30, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await analytics.GetDashboardAsync(days, cancellationToken));

    [HttpGet("analytics/museums")]
    public async Task<ActionResult<AnalyticsResponseDto>> Museums([FromQuery] int days = 30, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await analytics.GetMuseumsAsync(days, cancellationToken));

    [HttpGet("analytics/sessions")]
    public async Task<ActionResult<AnalyticsResponseDto>> Sessions([FromQuery] int days = 30, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await analytics.GetSessionsAsync(days, cancellationToken));

    [HttpGet("analytics/prices")]
    public async Task<ActionResult<AnalyticsResponseDto>> Prices([FromQuery] int days = 30, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await analytics.GetPricesAsync(days, cancellationToken));

    [HttpGet("analytics/reservations")]
    public async Task<ActionResult<AnalyticsResponseDto>> Reservations([FromQuery] int days = 30, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await analytics.GetReservationsAsync(days, cancellationToken));

    [HttpGet("analytics/users")]
    public async Task<ActionResult<AnalyticsResponseDto>> Users([FromQuery] int days = 30, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await analytics.GetUsersAsync(days, cancellationToken));

    [HttpGet("audit-logs")]
    public Task<PagedResult<AuditLogDto>> AuditLogs([FromQuery] AuditLogQuery query, CancellationToken cancellationToken) =>
        administration.ListAuditLogsAsync(query, cancellationToken);
}
