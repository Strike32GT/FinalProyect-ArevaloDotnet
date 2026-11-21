using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Application.Common;
using Riku.Domain.Identity;
using Riku.Domain.Reservations;
using Riku.Domain.Scheduling;
using Riku.Domain.Ticketing;

namespace Riku.Application.Administration;

public sealed record DashboardDto(
    int ActiveMuseums,
    int UpcomingSessions,
    int SessionsToday,
    int RegisteredVisitors,
    IReadOnlyDictionary<ReservationStatus, int> ReservationsByStatus,
    decimal ConfirmedRevenue,
    string Currency,
    int TicketsIssued,
    int TicketsUsed,
    int TicketsUsedToday);

public sealed record AuditLogQuery(string? EntityName = null, Guid? UserId = null, string? Action = null, DateTime? From = null, DateTime? To = null, int Page = 1, int PageSize = 20);

public sealed record AuditLogDto(long Id, Guid? UserId, string? UserEmail, string EntityName, string EntityId, string Action, string? OldValues, string? NewValues, DateTime CreatedAt);

/// <summary>Consultas operativas del panel administrativo y auditoría.</summary>
public sealed class AdministrationService(IRikuDbContext db, IClock clock)
{
    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var today = clock.LocalToday;
        var localMidnightUtc = clock.UtcNow - (clock.LocalNow - clock.LocalNow.Date);

        var activeMuseums = await db.Museums.CountAsync(museum => museum.IsActive, cancellationToken);
        var upcomingSessions = await db.VisitSessions.CountAsync(session => session.Status == VisitSessionStatus.Open && session.VisitDate >= today, cancellationToken);
        var sessionsToday = await db.VisitSessions.CountAsync(session => session.Status != VisitSessionStatus.Cancelled && session.VisitDate == today, cancellationToken);
        var visitors = await db.UserRoles.CountAsync(role => role.RoleId == RoleNames.VisitorId, cancellationToken);

        var byStatus = await db.Reservations
            .GroupBy(reservation => reservation.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var revenue = await db.Reservations
            .Where(reservation => reservation.Status == ReservationStatus.Confirmed)
            .SumAsync(reservation => (decimal?)reservation.TotalAmount, cancellationToken) ?? 0m;

        var ticketsIssued = await db.Tickets.CountAsync(cancellationToken);
        var ticketsUsed = await db.Tickets.CountAsync(ticket => ticket.Status == TicketStatus.Used, cancellationToken);
        var ticketsUsedToday = await db.Tickets.CountAsync(ticket => ticket.UsedAt != null && ticket.UsedAt >= localMidnightUtc, cancellationToken);

        var statuses = Enum.GetValues<ReservationStatus>()
            .ToDictionary(status => status, status => byStatus.FirstOrDefault(item => item.Status == status)?.Count ?? 0);

        return new DashboardDto(
            activeMuseums,
            upcomingSessions,
            sessionsToday,
            visitors,
            statuses,
            revenue,
            TicketType.DefaultCurrency,
            ticketsIssued,
            ticketsUsed,
            ticketsUsedToday);
    }

    public async Task<PagedResult<AuditLogDto>> ListAuditLogsAsync(AuditLogQuery query, CancellationToken cancellationToken)
    {
        var logs =
            from log in db.AuditLogs.AsNoTracking()
            join user in db.Users on log.UserId equals user.Id into users
            from user in users.DefaultIfEmpty()
            select new { Log = log, UserEmail = user == null ? null : user.Email };

        if (!string.IsNullOrWhiteSpace(query.EntityName))
        {
            logs = logs.Where(item => item.Log.EntityName == query.EntityName.Trim());
        }

        if (query.UserId is { } userId)
        {
            logs = logs.Where(item => item.Log.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            logs = logs.Where(item => item.Log.Action == query.Action.Trim());
        }

        if (query.From is { } from)
        {
            logs = logs.Where(item => item.Log.CreatedAt >= from);
        }

        if (query.To is { } to)
        {
            logs = logs.Where(item => item.Log.CreatedAt <= to);
        }

        var page = await logs
            .OrderByDescending(item => item.Log.Id)
            .ToPagedResultAsync(new PageRequest(query.Page, query.PageSize), cancellationToken);

        return page.Map(item => new AuditLogDto(
            item.Log.Id,
            item.Log.UserId,
            item.UserEmail,
            item.Log.EntityName,
            item.Log.EntityId,
            item.Log.Action,
            item.Log.OldValues,
            item.Log.NewValues,
            item.Log.CreatedAt));
    }
}
