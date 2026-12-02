using System.ComponentModel.DataAnnotations;
using Riku.Domain.Identity;

namespace Riku.Application.Identity;

public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(320)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password,
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName);

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(320)] string Email,
    [Required, MaxLength(128)] string Password);

/// <summary>Credencial de identidad emitida por Google Identity Services.</summary>
public sealed record GoogleLoginRequest([Required, MinLength(20)] string Credential);

/// <summary>Identidad verificada por el proveedor externo; nunca procede de campos enviados por el navegador.</summary>
public sealed record GoogleIdentity(string Subject, string Email, string? FirstName, string? LastName, string? PictureUrl);

/// <summary>Valida un ID token de Google contra la audiencia configurada para Riku.</summary>
public interface IGoogleIdentityValidator
{
    bool IsConfigured { get; }
    Task<GoogleIdentity?> ValidateAsync(string credential, CancellationToken cancellationToken);
}

public sealed record UpdateProfileRequest(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Required, EmailAddress, MaxLength(320)] string Email);

public sealed record ChangePasswordRequest(
    [Required, MaxLength(128)] string CurrentPassword,
    [Required, MinLength(8), MaxLength(128)] string NewPassword);

public sealed record CreateUserRequest(
    [Required, EmailAddress, MaxLength(320)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password,
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Required] string Role);

public sealed record UpdateUserRequest(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Required, EmailAddress, MaxLength(320)] string Email,
    [Required] string Role,
    bool IsActive);

public sealed record UserQuery(string? Search = null, string? Role = null, bool? IsActive = null, int Page = 1, int PageSize = 20);

public sealed record UserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string FullName,
    IReadOnlyList<string> Roles,
    bool IsActive,
    string? AvatarUrl,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static UserDto From(User user) => new(
        user.Id,
        user.Email,
        user.FirstName,
        user.LastName,
        user.FullName,
        user.Roles.Select(role => RoleNames.NameOf(role.RoleId)).OrderBy(name => name).ToList(),
        user.IsActive,
        user.AvatarUrl,
        user.CreatedAt,
        user.UpdatedAt);
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);

public sealed record AuthResponse(string AccessToken, string TokenType, DateTime ExpiresAt, UserDto User);

public enum PasswordCheck
{
    Failed,
    Success,
    SuccessRehashNeeded
}

public interface IPasswordHasher
{
    string Hash(User user, string password);
    PasswordCheck Verify(User user, string hashedPassword, string providedPassword);
}

public interface ITokenService
{
    AccessToken Create(User user, IReadOnlyCollection<string> roles);
}
