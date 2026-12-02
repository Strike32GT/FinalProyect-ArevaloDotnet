using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Riku.Application.Abstractions;
using Riku.Domain.Identity;
using IPasswordHasher = Riku.Application.Identity.IPasswordHasher;

namespace Riku.Infrastructure.Persistence.Seed;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Aplica migraciones pendientes al iniciar. En producción puede reemplazarse por un bundle de migraciones.</summary>
    public bool ApplyMigrationsOnStartup { get; set; }

    /// <summary>Sincroniza el catálogo de museos de demostración, sus tarifas, sesiones e imágenes.</summary>
    public bool SeedDemoData { get; set; }

    /// <summary>Administrador inicial. Se crea solo si no existe ningún administrador.</summary>
    public string? AdminEmail { get; set; }
    public string? AdminPassword { get; set; }
    public string AdminFirstName { get; set; } = "Administrador";
    public string AdminLastName { get; set; } = "Riku";
}

public sealed class DatabaseInitializer(
    RikuDbContext db,
    IPasswordHasher passwordHasher,
    IClock clock,
    IOptions<DatabaseOptions> options,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;

        if (settings.ApplyMigrationsOnStartup)
        {
            logger.LogInformation("Aplicando migraciones pendientes de SQL Server.");
            await db.Database.MigrateAsync(cancellationToken);
        }

        await EnsureAdministratorAsync(settings, cancellationToken);

        if (settings.SeedDemoData)
        {
            await DemoDataSeeder.SeedAsync(db, clock, logger, cancellationToken);
        }
    }

    private async Task EnsureAdministratorAsync(DatabaseOptions settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.AdminEmail) || string.IsNullOrWhiteSpace(settings.AdminPassword))
        {
            return;
        }

        var hasAdministrator = await db.UserRoles.AnyAsync(role => role.RoleId == RoleNames.AdministratorId, cancellationToken);
        if (hasAdministrator)
        {
            return;
        }

        if (settings.AdminPassword.Length < 12)
        {
            throw new InvalidOperationException("Database:AdminPassword debe tener al menos 12 caracteres.");
        }

        var email = User.NormalizeEmail(settings.AdminEmail);
        var user = await db.Users.Include(item => item.Roles).FirstOrDefaultAsync(item => item.Email == email, cancellationToken);
        if (user is null)
        {
            user = User.Create(email, settings.AdminFirstName, settings.AdminLastName, clock.UtcNow);
            user.SetPasswordHash(passwordHasher.Hash(user, settings.AdminPassword), clock.UtcNow);
            db.Users.Add(user);
        }

        user.AssignRole(RoleNames.AdministratorId, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Se creó el administrador inicial {Email}.", email);
    }
}
