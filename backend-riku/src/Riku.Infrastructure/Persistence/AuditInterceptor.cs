using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Riku.Application.Abstractions;
using Riku.Domain.Administration;
using Riku.Domain.Ticketing;

namespace Riku.Infrastructure.Persistence;

/// <summary>
/// Registra en <c>AuditLogs</c> los cambios realizados por administradores dentro de la misma
/// transacción de <c>SaveChanges</c>. Excluye secretos y columnas técnicas.
/// </summary>
public sealed class AuditInterceptor(ICurrentUser currentUser, IClock clock) : SaveChangesInterceptor
{
    private static readonly HashSet<string> ExcludedProperties = ["PasswordHash", "RowVersion"];
    private static readonly HashSet<Type> ExcludedEntities = [typeof(AuditLog), typeof(TicketScan)];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        AddAuditEntries(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        AddAuditEntries(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void AddAuditEntries(DbContext? context)
    {
        if (context is null || !currentUser.IsAdministrator)
        {
            return;
        }

        context.ChangeTracker.DetectChanges();

        var entries = context.ChangeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(entry => !ExcludedEntities.Contains(entry.Entity.GetType()))
            .ToList();

        var now = clock.UtcNow;
        foreach (var entry in entries)
        {
            var (oldValues, newValues) = Describe(entry);
            if (entry.State == EntityState.Modified && newValues.Count == 0)
            {
                continue;
            }

            context.Add(new AuditLog(
                currentUser.UserId,
                entry.Metadata.ClrType.Name,
                KeyOf(entry),
                entry.State.ToString(),
                oldValues.Count == 0 ? null : JsonSerializer.Serialize(oldValues),
                newValues.Count == 0 ? null : JsonSerializer.Serialize(newValues),
                now));
        }
    }

    private static (Dictionary<string, object?> OldValues, Dictionary<string, object?> NewValues) Describe(EntityEntry entry)
    {
        var oldValues = new Dictionary<string, object?>();
        var newValues = new Dictionary<string, object?>();

        foreach (var property in entry.Properties)
        {
            var name = property.Metadata.Name;
            if (ExcludedProperties.Contains(name))
            {
                continue;
            }

            switch (entry.State)
            {
                case EntityState.Added:
                    newValues[name] = Format(property.CurrentValue);
                    break;
                case EntityState.Deleted:
                    oldValues[name] = Format(property.OriginalValue);
                    break;
                case EntityState.Modified when property.IsModified && !Equals(property.OriginalValue, property.CurrentValue):
                    oldValues[name] = Format(property.OriginalValue);
                    newValues[name] = Format(property.CurrentValue);
                    break;
            }
        }

        return (oldValues, newValues);
    }

    private static object? Format(object? value) => value switch
    {
        Enum enumValue => enumValue.ToString(),
        DateOnly date => date.ToString("yyyy-MM-dd"),
        TimeOnly time => time.ToString("HH:mm"),
        _ => value
    };

    private static string KeyOf(EntityEntry entry)
    {
        var key = entry.Metadata.FindPrimaryKey();
        if (key is null)
        {
            return string.Empty;
        }

        return string.Join("|", key.Properties.Select(property => entry.Property(property.Name).CurrentValue?.ToString()));
    }
}
