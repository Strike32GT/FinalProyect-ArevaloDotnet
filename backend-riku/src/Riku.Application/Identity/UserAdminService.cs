using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Application.Common;
using Riku.Domain.Common;
using Riku.Domain.Identity;

namespace Riku.Application.Identity;

/// <summary>Gestión administrativa de cuentas y roles.</summary>
public sealed class UserAdminService(IRikuDbContext db, ICurrentUser currentUser, IPasswordHasher passwordHasher, IClock clock)
{
    public async Task<PagedResult<UserDto>> ListAsync(UserQuery query, CancellationToken cancellationToken)
    {
        var users = db.Users.AsNoTracking().Include(user => user.Roles).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            users = users.Where(user => user.Email.Contains(search) || user.FirstName.Contains(search) || user.LastName.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Role) && RoleNames.IsKnown(query.Role))
        {
            var roleId = RoleNames.IdOf(query.Role);
            users = users.Where(user => user.Roles.Any(role => role.RoleId == roleId));
        }

        if (query.IsActive is { } isActive)
        {
            users = users.Where(user => user.IsActive == isActive);
        }

        var page = await users
            .OrderByDescending(user => user.CreatedAt)
            .ToPagedResultAsync(new PageRequest(query.Page, query.PageSize), cancellationToken);

        return page.Map(UserDto.From);
    }

    public async Task<Result<UserDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().Include(item => item.Roles).FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return user is null ? UserNotFound() : UserDto.From(user);
    }

    public async Task<Result<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        if (!RoleNames.IsKnown(request.Role))
        {
            return InvalidRole();
        }

        var email = User.NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return Error.Conflict("auth.email_taken", "Ya existe una cuenta registrada con ese correo.");
        }

        var user = User.Create(email, request.FirstName, request.LastName, clock.UtcNow);
        user.SetPasswordHash(passwordHasher.Hash(user, request.Password), clock.UtcNow);
        user.AssignRole(RoleNames.IdOf(request.Role), clock.UtcNow);

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return UserDto.From(user);
    }

    public async Task<Result<UserDto>> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        if (!RoleNames.IsKnown(request.Role))
        {
            return InvalidRole();
        }

        var user = await db.Users.Include(item => item.Roles).FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (user is null)
        {
            return UserNotFound();
        }

        var isSelf = currentUser.UserId == user.Id;
        if (isSelf && (!request.IsActive || request.Role != RoleNames.Administrator))
        {
            return Error.Conflict("users.self_lockout", "No puedes desactivar ni quitar el rol de administrador a tu propia cuenta.");
        }

        var email = User.NormalizeEmail(request.Email);
        if (email != user.Email && await db.Users.AnyAsync(item => item.Email == email && item.Id != id, cancellationToken))
        {
            return Error.Conflict("auth.email_taken", "Ya existe una cuenta registrada con ese correo.");
        }

        user.UpdateProfile(request.FirstName, request.LastName, email, clock.UtcNow);
        user.SetActive(request.IsActive, clock.UtcNow);

        var roleId = RoleNames.IdOf(request.Role);
        foreach (var existing in user.Roles.Where(role => role.RoleId != roleId).Select(role => role.RoleId).ToList())
        {
            user.RemoveRole(existing);
        }

        user.AssignRole(roleId, clock.UtcNow);

        await db.SaveChangesAsync(cancellationToken);
        return UserDto.From(user);
    }

    /// <summary>Elimina físicamente una cuenta que aún no tiene historial operativo.</summary>
    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.UserId == id)
        {
            return Error.Conflict("users.self_delete", "No puedes eliminar tu propia cuenta.");
        }

        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (user is null)
        {
            return UserNotFound();
        }

        var hasOperationalHistory = await db.Reservations.AnyAsync(item => item.UserId == id, cancellationToken)
            || await db.TicketScans.AnyAsync(item => item.ScannedByUserId == id, cancellationToken);
        if (hasOperationalHistory)
        {
            return Error.Conflict("users.has_history", "No se puede eliminar una cuenta con reservas o validaciones registradas.");
        }

        db.Users.Remove(user);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static Error UserNotFound() => Error.NotFound("users.not_found", "El usuario no existe.");

    private static Error InvalidRole() => Error.Validation("users.invalid_role", $"El rol debe ser uno de: {string.Join(", ", RoleNames.All)}.");
}
