using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Domain.Common;
using Riku.Domain.Identity;

namespace Riku.Application.Identity;

/// <summary>Registro y acceso de usuarios.</summary>
public sealed class AuthService(IRikuDbContext db, IPasswordHasher passwordHasher, ITokenService tokenService, IGoogleIdentityValidator googleIdentityValidator, IClock clock)
{
    private static readonly Error InvalidCredentials = Error.Unauthorized("auth.invalid_credentials", "El correo o la contraseña no son correctos.");

    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return Error.Conflict("auth.email_taken", "Ya existe una cuenta registrada con ese correo.");
        }

        var user = User.Create(email, request.FirstName, request.LastName, clock.UtcNow);
        user.SetPasswordHash(passwordHasher.Hash(user, request.Password), clock.UtcNow);
        user.AssignRole(RoleNames.VisitorId, clock.UtcNow);

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return CreateResponse(user);
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        var user = await db.Users
            .Include(item => item.Roles)
            .FirstOrDefaultAsync(item => item.Email == email, cancellationToken);

        if (user is null)
        {
            return InvalidCredentials;
        }

        var check = passwordHasher.Verify(user, user.PasswordHash, request.Password);
        if (check == PasswordCheck.Failed)
        {
            return InvalidCredentials;
        }

        if (!user.IsActive)
        {
            return Error.Forbidden("auth.account_disabled", "La cuenta está desactivada. Comunícate con el administrador.");
        }

        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            user.SetPasswordHash(passwordHasher.Hash(user, request.Password), clock.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return CreateResponse(user);
    }

    /// <summary>Inicia o crea una cuenta de visitante a partir de una identidad Google validada en el servidor.</summary>
    public async Task<Result<AuthResponse>> LoginWithGoogleAsync(GoogleLoginRequest request, CancellationToken cancellationToken)
    {
        if (!googleIdentityValidator.IsConfigured)
        {
            return Error.Validation("auth.google_not_configured", "El acceso con Google no está configurado todavía.");
        }

        var identity = await googleIdentityValidator.ValidateAsync(request.Credential, cancellationToken);
        if (identity is null)
        {
            return Error.Unauthorized("auth.google_invalid_credential", "No se pudo verificar la identidad de Google.");
        }

        var email = User.NormalizeEmail(identity.Email);
        var user = await db.Users.Include(item => item.Roles)
            .FirstOrDefaultAsync(item => item.Email == email, cancellationToken);

        if (user is null)
        {
            var firstName = string.IsNullOrWhiteSpace(identity.FirstName) ? "Visitante" : identity.FirstName;
            var lastName = string.IsNullOrWhiteSpace(identity.LastName) ? "Riku" : identity.LastName;
            user = User.Create(email, firstName, lastName, clock.UtcNow);
            user.SetPasswordHash(passwordHasher.Hash(user, Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48))), clock.UtcNow);
            user.AssignRole(RoleNames.VisitorId, clock.UtcNow);
            db.Users.Add(user);
        }

        if (!string.IsNullOrWhiteSpace(identity.PictureUrl))
        {
            user.UpdateAvatar(identity.PictureUrl, clock.UtcNow);
        }

        await db.SaveChangesAsync(cancellationToken);

        if (!user.IsActive)
        {
            return Error.Forbidden("auth.account_disabled", "La cuenta está desactivada. Comunícate con el administrador.");
        }

        return CreateResponse(user);
    }

    private AuthResponse CreateResponse(User user)
    {
        var dto = UserDto.From(user);
        var token = tokenService.Create(user, dto.Roles.ToList());
        return new AuthResponse(token.Token, "Bearer", token.ExpiresAt, dto);
    }
}
