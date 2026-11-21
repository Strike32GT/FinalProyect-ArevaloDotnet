namespace Riku.Domain.Administration;

/// <summary>Registro de una operación administrativa relevante.</summary>
public sealed class AuditLog
{
    private AuditLog()
    {
    }

    public AuditLog(Guid? userId, string entityName, string entityId, string action, string? oldValues, string? newValues, DateTime createdAt)
    {
        UserId = userId;
        EntityName = entityName;
        EntityId = entityId;
        Action = action;
        OldValues = oldValues;
        NewValues = newValues;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }
    public Guid? UserId { get; private set; }
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }
    public DateTime CreatedAt { get; private set; }
}
