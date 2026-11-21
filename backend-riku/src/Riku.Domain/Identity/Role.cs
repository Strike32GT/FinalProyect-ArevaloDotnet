namespace Riku.Domain.Identity;

public sealed class Role
{
    private Role()
    {
    }

    public Role(Guid id, string name, string description)
    {
        Id = id;
        Name = name;
        Description = description;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
}

public sealed class UserRole
{
    private UserRole()
    {
    }

    internal UserRole(Guid userId, Guid roleId, DateTime assignedAt)
    {
        UserId = userId;
        RoleId = roleId;
        AssignedAt = assignedAt;
    }

    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public DateTime AssignedAt { get; private set; }
    public Role? Role { get; private set; }
}

/// <summary>Roles fijos del sistema. Los identificadores se siembran en la migración inicial.</summary>
public static class RoleNames
{
    public const string Visitor = "Visitor";
    public const string Administrator = "Administrator";

    public static readonly Guid VisitorId = new("8d3f8a52-6c1b-4f7e-9a57-1b0c2f6e7a01");
    public static readonly Guid AdministratorId = new("2f6b1c94-0e8d-4a3b-b5c1-7d9e0a4f3b02");

    public static readonly IReadOnlyList<string> All = [Visitor, Administrator];

    public static Guid IdOf(string roleName) => roleName switch
    {
        Visitor => VisitorId,
        Administrator => AdministratorId,
        _ => throw new ArgumentOutOfRangeException(nameof(roleName), roleName, "Rol desconocido.")
    };

    public static string NameOf(Guid roleId) =>
        roleId == AdministratorId ? Administrator : roleId == VisitorId ? Visitor : "Unknown";

    public static bool IsKnown(string roleName) => All.Contains(roleName);
}
