using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Riku.Infrastructure.Persistence;

/// <summary>
/// Permite ejecutar <c>dotnet ef</c> sin levantar la API. La cadena se toma de
/// <c>ConnectionStrings__Riku</c>; si no existe, se usa una cadena local sin credenciales
/// solo para generar migraciones.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<RikuDbContext>
{
    public RikuDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Riku")
            ?? "Server=127.0.0.1,1433;Database=Riku;Integrated Security=true;TrustServerCertificate=true";

        var options = new DbContextOptionsBuilder<RikuDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(RikuDbContext).Assembly.FullName))
            .Options;

        return new RikuDbContext(options);
    }
}
