using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Application.Common;
using Riku.Domain.Catalog;
using Riku.Domain.Common;
using Riku.Domain.Scheduling;

namespace Riku.Application.Scheduling;

/// <summary>Programación de sesiones y consulta de disponibilidad.</summary>
public sealed class SessionService(IRikuDbContext db, IClock clock)
{
    /// <summary>Sesiones futuras y abiertas de un museo activo, con precios por tipo de entrada.</summary>
    public async Task<Result<PagedResult<SessionDto>>> ListAvailableAsync(Guid museumId, SessionQuery query, CancellationToken cancellationToken)
    {
        if (!await db.Museums.AnyAsync(museum => museum.Id == museumId && museum.IsActive, cancellationToken))
        {
            return Error.NotFound("museum.not_found", "El museo no existe.");
        }

        var today = clock.LocalToday;
        var now = TimeOnly.FromDateTime(clock.LocalNow);
        var from = query.From is { } requestedFrom && requestedFrom > today ? requestedFrom : today;

        var sessions = db.VisitSessions.AsNoTracking()
            .Where(session => session.MuseumId == museumId && session.Status == VisitSessionStatus.Open)
            .Where(session => session.VisitDate > from || (session.VisitDate == from && (from > today || session.StartsAt > now)));

        if (query.To is { } to)
        {
            sessions = sessions.Where(session => session.VisitDate <= to);
        }

        if (query.OnlyAvailable)
        {
            sessions = sessions.Where(session => session.ReservedCapacity < session.Capacity);
        }

        return await ProjectAsync(sessions, query, cancellationToken);
    }

    public async Task<PagedResult<SessionDto>> ListForAdminAsync(SessionQuery query, CancellationToken cancellationToken)
    {
        var sessions = db.VisitSessions.AsNoTracking();

        if (query.MuseumId is { } museumId)
        {
            sessions = sessions.Where(session => session.MuseumId == museumId);
        }

        if (query.From is { } from)
        {
            sessions = sessions.Where(session => session.VisitDate >= from);
        }

        if (query.To is { } to)
        {
            sessions = sessions.Where(session => session.VisitDate <= to);
        }

        if (query.Status is { } status)
        {
            sessions = sessions.Where(session => session.Status == status);
        }

        if (query.OnlyAvailable)
        {
            sessions = sessions.Where(session => session.ReservedCapacity < session.Capacity);
        }

        return await ProjectAsync(sessions, query, cancellationToken);
    }

    public async Task<Result<SessionDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var page = await ProjectAsync(db.VisitSessions.AsNoTracking().Where(session => session.Id == id), new SessionQuery(PageSize: 1), cancellationToken);
        return page.Items.Count == 0 ? SessionNotFound() : page.Items[0];
    }

    public async Task<Result<SessionDto>> CreateAsync(CreateSessionRequest request, CancellationToken cancellationToken)
    {
        if (!await db.Museums.AnyAsync(museum => museum.Id == request.MuseumId && museum.IsActive, cancellationToken))
        {
            return Error.Validation("museum.not_found", "El museo no existe o está inactivo.");
        }

        if (request.VisitDate < clock.LocalToday)
        {
            return Error.Validation("session.past_date", "No se pueden programar sesiones en fechas pasadas.");
        }

        if (await OverlapsAsync(request.MuseumId, request.VisitDate, request.StartsAt, request.EndsAt, null, cancellationToken))
        {
            return OverlapError();
        }

        var created = VisitSession.Create(request.MuseumId, request.VisitDate, request.StartsAt, request.EndsAt, request.Capacity);
        if (created.IsFailure)
        {
            return created.Error!;
        }

        db.VisitSessions.Add(created.Value);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(created.Value.Id, cancellationToken);
    }

    public async Task<Result<SessionDto>> UpdateAsync(Guid id, UpdateSessionRequest request, CancellationToken cancellationToken)
    {
        var session = await db.VisitSessions.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (session is null)
        {
            return SessionNotFound();
        }

        if (await OverlapsAsync(session.MuseumId, request.VisitDate, request.StartsAt, request.EndsAt, id, cancellationToken))
        {
            return OverlapError();
        }

        var update = session.Update(request.VisitDate, request.StartsAt, request.EndsAt, request.Capacity);
        if (update.IsFailure)
        {
            return update.Error!;
        }

        var status = session.ChangeStatus(request.Status);
        if (status.IsFailure)
        {
            return status.Error!;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyError();
        }

        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Solo se eliminan sesiones sin reservas; las demás deben cerrarse o cancelarse.</summary>
    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var session = await db.VisitSessions.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (session is null)
        {
            return SessionNotFound();
        }

        if (await db.Reservations.AnyAsync(reservation => reservation.VisitSessionId == id, cancellationToken))
        {
            return Error.Conflict("session.has_reservations", "La sesión tiene reservas. Cámbiala a estado Closed o Cancelled en lugar de eliminarla.");
        }

        db.VisitSessions.Remove(session);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<PagedResult<SessionDto>> ProjectAsync(IQueryable<VisitSession> sessions, SessionQuery query, CancellationToken cancellationToken)
    {
        var page = await sessions
            .Join(db.Museums, session => session.MuseumId, museum => museum.Id, (session, museum) => new { Session = session, MuseumName = museum.Name, museum.MuseumType })
            .OrderBy(item => item.Session.VisitDate)
            .ThenBy(item => item.Session.StartsAt)
            .ThenBy(item => item.MuseumName)
            .ToPagedResultAsync(new PageRequest(query.Page, query.PageSize), cancellationToken);

        var museumIds = page.Items.Select(item => item.Session.MuseumId).Distinct().ToList();
        var ticketTypes = await db.TicketTypes.AsNoTracking()
            .Include(type => type.Prices)
            .Where(type => museumIds.Contains(type.MuseumId) && type.IsActive)
            .OrderBy(type => type.Name)
            .ToListAsync(cancellationToken);

        var localNow = clock.LocalNow;
        return page.Map(item =>
        {
            var session = item.Session;
            var prices = ticketTypes
                .Where(type => type.MuseumId == session.MuseumId)
                .Select(type => (type, price: type.ResolvePrice(session.VisitDate)))
                .Where(pair => pair.price is not null)
                .Select(pair => new SessionPriceDto(pair.type.Id, pair.type.Name, item.MuseumType == MuseumType.National ? 0m : pair.price!.Amount, pair.price.Currency))
                .ToList();

            var bookable = session.Status == VisitSessionStatus.Open && !session.HasStarted(localNow) && session.AvailableCapacity > 0 && prices.Count > 0;

            return new SessionDto(
                session.Id,
                session.MuseumId,
                item.MuseumName,
                session.VisitDate,
                session.StartsAt,
                session.EndsAt,
                session.Capacity,
                session.ReservedCapacity,
                session.AvailableCapacity,
                session.Status,
                bookable,
                prices);
        });
    }

    private Task<bool> OverlapsAsync(Guid museumId, DateOnly date, TimeOnly startsAt, TimeOnly endsAt, Guid? excludeId, CancellationToken cancellationToken) =>
        db.VisitSessions.AnyAsync(session =>
            session.MuseumId == museumId &&
            session.VisitDate == date &&
            session.Status != VisitSessionStatus.Cancelled &&
            session.Id != excludeId &&
            session.StartsAt < endsAt &&
            startsAt < session.EndsAt,
            cancellationToken);

    private static Error SessionNotFound() => Error.NotFound("session.not_found", "La sesión no existe.");

    private static Error OverlapError() => Error.Conflict("session.overlap", "Ya existe una sesión del museo que se cruza con ese horario.");

    internal static Error ConcurrencyError() =>
        Error.Conflict("session.concurrency", "La disponibilidad cambió mientras se procesaba la operación. Actualiza e inténtalo de nuevo.");
}
