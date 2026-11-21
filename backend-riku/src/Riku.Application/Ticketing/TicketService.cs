using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Riku.Application.Abstractions;
using Riku.Application.Common;
using Riku.Domain.Common;
using Riku.Domain.Ticketing;

namespace Riku.Application.Ticketing;

/// <summary>Consulta de boletos y validación en el acceso del museo.</summary>
public sealed class TicketService(IRikuDbContext db, ICurrentUser currentUser, IClock clock, IOptions<TicketingOptions> options)
{
    public async Task<Result<PagedResult<TicketDto>>> ListMineAsync(TicketQuery query, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return Error.Unauthorized("auth.required", "Inicia sesión para ver tus entradas.");
        }

        return await ListAsync(query, userId, cancellationToken);
    }

    public Task<PagedResult<TicketDto>> ListForAdminAsync(TicketQuery query, CancellationToken cancellationToken) =>
        ListAsync(query, null, cancellationToken);

    public async Task<Result<TicketDto>> GetByCodeAsync(string code, CancellationToken cancellationToken)
    {
        var normalized = NormalizeCode(code);
        var ticket = await Rows().FirstOrDefaultAsync(row => row.Code == normalized, cancellationToken);
        if (ticket is null || !(currentUser.IsAdministrator || currentUser.UserId == ticket.UserId))
        {
            return TicketNotFound();
        }

        return ticket.ToDto();
    }

    /// <summary>Valida un código y registra el intento aunque sea rechazado.</summary>
    public async Task<Result<TicketValidationDto>> ValidateAsync(ValidateTicketRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } adminId)
        {
            return Error.Unauthorized("auth.required", "Inicia sesión como administrador.");
        }

        var code = NormalizeCode(request.Code);
        var ticket = await db.Tickets.FirstOrDefaultAsync(item => item.Code == code, cancellationToken);
        if (ticket is null)
        {
            return TicketNotFound();
        }

        var row = await Rows().FirstAsync(item => item.Id == ticket.Id, cancellationToken);
        var scan = ticket.Validate(row.VisitDate, clock.LocalToday, options.Value.RequireVisitDate, adminId, clock.UtcNow, request.Notes);
        db.TicketScans.Add(scan);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Error.Conflict("ticket.concurrency", "La entrada se validó en otro punto de acceso al mismo tiempo. Vuelve a consultarla.");
        }

        var dto = row.ToDto() with { Status = ticket.Status, UsedAt = ticket.UsedAt };
        return new TicketValidationDto(scan.Result, scan.Result == TicketScanResult.Accepted, Describe(scan.Result, row.VisitDate), scan.ScannedAt, dto);
    }

    public async Task<Result<IReadOnlyList<TicketScanDto>>> ListScansAsync(string code, CancellationToken cancellationToken)
    {
        var normalized = NormalizeCode(code);
        var ticketId = await db.Tickets.Where(ticket => ticket.Code == normalized).Select(ticket => (Guid?)ticket.Id).FirstOrDefaultAsync(cancellationToken);
        if (ticketId is null)
        {
            return TicketNotFound();
        }

        var scans = await (
                from scan in db.TicketScans.AsNoTracking()
                join user in db.Users on scan.ScannedByUserId equals user.Id
                where scan.TicketId == ticketId
                orderby scan.ScannedAt descending
                select new TicketScanDto(scan.Id, scan.Result, scan.ScannedAt, user.Id, user.FirstName + " " + user.LastName, scan.Notes))
            .ToListAsync(cancellationToken);

        return scans;
    }

    private async Task<PagedResult<TicketDto>> ListAsync(TicketQuery query, Guid? userId, CancellationToken cancellationToken)
    {
        var rows = Rows();

        if (userId is { } owner)
        {
            rows = rows.Where(row => row.UserId == owner);
        }

        if (query.Status is { } status)
        {
            rows = rows.Where(row => row.Status == status);
        }

        if (query.ReservationId is { } reservationId)
        {
            rows = rows.Where(row => row.ReservationId == reservationId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            rows = rows.Where(row => row.Code.Contains(search) || row.ReservationCode.Contains(search) || row.HolderEmail.Contains(search) || row.MuseumName.Contains(search));
        }

        var page = await rows
            .OrderByDescending(row => row.VisitDate)
            .ThenBy(row => row.StartsAt)
            .ThenBy(row => row.Code)
            .ToPagedResultAsync(new PageRequest(query.Page, query.PageSize), cancellationToken);

        return page.Map(row => row.ToDto());
    }

    private IQueryable<TicketRow> Rows() =>
        from ticket in db.Tickets.AsNoTracking()
        join item in db.ReservationItems on ticket.ReservationItemId equals item.Id
        join reservation in db.Reservations on item.ReservationId equals reservation.Id
        join session in db.VisitSessions on reservation.VisitSessionId equals session.Id
        join museum in db.Museums on session.MuseumId equals museum.Id
        join type in db.TicketTypes on item.TicketTypeId equals type.Id
        join user in db.Users on reservation.UserId equals user.Id
        select new TicketRow
        {
            Id = ticket.Id,
            Code = ticket.Code,
            Status = ticket.Status,
            IssuedAt = ticket.IssuedAt,
            UsedAt = ticket.UsedAt,
            ReservationId = reservation.Id,
            ReservationCode = reservation.Code,
            MuseumId = museum.Id,
            MuseumName = museum.Name,
            VisitDate = session.VisitDate,
            StartsAt = session.StartsAt,
            EndsAt = session.EndsAt,
            TicketTypeName = type.Name,
            UserId = user.Id,
            HolderName = user.FirstName + " " + user.LastName,
            HolderEmail = user.Email
        };

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    private static string Describe(TicketScanResult result, DateOnly visitDate) => result switch
    {
        TicketScanResult.Accepted => "Entrada válida. Acceso permitido.",
        TicketScanResult.AlreadyUsed => "La entrada ya fue utilizada.",
        TicketScanResult.Cancelled => "La entrada fue anulada.",
        TicketScanResult.Expired => "La fecha de visita de la entrada ya pasó.",
        TicketScanResult.NotForToday => $"La entrada corresponde al {visitDate:yyyy-MM-dd}.",
        _ => "Resultado desconocido."
    };

    private static Error TicketNotFound() => Error.NotFound("ticket.not_found", "No existe una entrada con ese código.");

    private sealed class TicketRow
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = string.Empty;
        public TicketStatus Status { get; init; }
        public DateTime IssuedAt { get; init; }
        public DateTime? UsedAt { get; init; }
        public Guid ReservationId { get; init; }
        public string ReservationCode { get; init; } = string.Empty;
        public Guid MuseumId { get; init; }
        public string MuseumName { get; init; } = string.Empty;
        public DateOnly VisitDate { get; init; }
        public TimeOnly StartsAt { get; init; }
        public TimeOnly EndsAt { get; init; }
        public string TicketTypeName { get; init; } = string.Empty;
        public Guid UserId { get; init; }
        public string HolderName { get; init; } = string.Empty;
        public string HolderEmail { get; init; } = string.Empty;

        public TicketDto ToDto() => new(
            Id, Code, Status, IssuedAt, UsedAt, ReservationId, ReservationCode, MuseumId, MuseumName,
            VisitDate, StartsAt, EndsAt, TicketTypeName, HolderName, HolderEmail);
    }
}
