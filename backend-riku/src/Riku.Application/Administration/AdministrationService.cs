using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Application.Common;

namespace Riku.Application.Administration;

public sealed record AuditLogQuery(string? EntityName = null, Guid? UserId = null, string? Action = null, DateTime? From = null, DateTime? To = null, int Page = 1, int PageSize = 20);

public sealed record AuditLogDto(long Id, Guid? UserId, string? UserEmail, string EntityName, string EntityId, string Action, string? OldValues, string? NewValues, DateTime CreatedAt);

/// <summary>Consultas operativas del panel administrativo y auditoría.</summary>
public sealed class AdministrationService(IRikuDbContext db)
{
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
