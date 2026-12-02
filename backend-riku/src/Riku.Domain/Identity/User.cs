namespace Riku.Domain.Identity;

public sealed class User
{
    private readonly List<UserRole> _roles = [];

    private User()
    {
    }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string? AvatarUrl { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<UserRole> Roles => _roles;

    public string FullName => $"{FirstName} {LastName}".Trim();

    public static User Create(string email, string firstName, string lastName, DateTime utcNow)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = NormalizeEmail(email),
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            IsActive = true,
            CreatedAt = utcNow,
            UpdatedAt = utcNow
        };
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public void SetPasswordHash(string passwordHash, DateTime utcNow)
    {
        PasswordHash = passwordHash;
        UpdatedAt = utcNow;
    }

    public void UpdateProfile(string firstName, string lastName, string email, DateTime utcNow)
    {
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = NormalizeEmail(email);
        UpdatedAt = utcNow;
    }

    public void UpdateAvatar(string? avatarUrl, DateTime utcNow)
    {
        AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim();
        UpdatedAt = utcNow;
    }

    public void SetActive(bool isActive, DateTime utcNow)
    {
        IsActive = isActive;
        UpdatedAt = utcNow;
    }

    public bool HasRole(Guid roleId) => _roles.Any(role => role.RoleId == roleId);

    public void AssignRole(Guid roleId, DateTime utcNow)
    {
        if (!HasRole(roleId))
        {
            _roles.Add(new UserRole(Id, roleId, utcNow));
        }
    }

    public void RemoveRole(Guid roleId) => _roles.RemoveAll(role => role.RoleId == roleId);
}
