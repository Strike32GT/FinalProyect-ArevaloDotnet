using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Domain.Common;
using Riku.Domain.Identity;

namespace Riku.Application.Identity;

/// <summary>Perfil del usuario autenticado.</summary>
public sealed class ProfileService(IRikuDbContext db, ICurrentUser currentUser, IPasswordHasher passwordHasher, IClock clock)
{
    public async Task<Result<UserDto>> GetAsync(CancellationToken cancellationToken)
    {
        var user = await LoadCurrentAsync(cancellationToken);
        return user is null ? NotFound() : UserDto.From(user);
    }

    public async Task<Result<UserDto>> UpdateAsync(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await LoadCurrentAsync(cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        var email = User.NormalizeEmail(request.Email);
        if (email != user.Email && await db.Users.AnyAsync(item => item.Email == email && item.Id != user.Id, cancellationToken))
        {
            return Error.Conflict("auth.email_taken", "Ya existe una cuenta registrada con ese correo.");
        }

        user.UpdateProfile(request.FirstName, request.LastName, email, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return UserDto.From(user);
    }

    public async Task<Result> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await LoadCurrentAsync(cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (passwordHasher.Verify(user, user.PasswordHash, request.CurrentPassword) == PasswordCheck.Failed)
        {
            return Error.Validation("auth.invalid_password", "La contraseña actual no es correcta.");
        }

        user.SetPasswordHash(passwordHasher.Hash(user, request.NewPassword), clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<User?> LoadCurrentAsync(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return null;
        }

        return await db.Users.Include(user => user.Roles).FirstOrDefaultAsync(user => user.Id == userId && user.IsActive, cancellationToken);
    }

    private static Error NotFound() => Error.Unauthorized("auth.user_not_found", "La sesión no corresponde a un usuario activo.");
}
