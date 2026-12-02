using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Riku.Application.Abstractions;
using Riku.Domain.Administration;
using Riku.Domain.Catalog;
using Riku.Domain.Identity;
using Riku.Domain.Reservations;
using Riku.Domain.Scheduling;
using Riku.Domain.Ticketing;

namespace Riku.Infrastructure.Persistence;

public sealed class RikuDbContext(DbContextOptions<RikuDbContext> options) : DbContext(options), IRikuDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<Museum> Museums => Set<Museum>();
    public DbSet<MuseumImage> MuseumImages => Set<MuseumImage>();
    public DbSet<OpeningHour> OpeningHours => Set<OpeningHour>();

    public DbSet<VisitSession> VisitSessions => Set<VisitSession>();
    public DbSet<TicketType> TicketTypes => Set<TicketType>();
    public DbSet<TicketPrice> TicketPrices => Set<TicketPrice>();

    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ReservationItem> ReservationItems => Set<ReservationItem>();
    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketScan> TicketScans => Set<TicketScan>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<NewsArticle> NewsArticles => Set<NewsArticle>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RikuDbContext).Assembly);

        // Los identificadores Guid se generan en el dominio; EF Core no debe tratarlos como generados por la base.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var key = entityType.FindPrimaryKey();
            if (key is { Properties.Count: 1 } && key.Properties[0].ClrType == typeof(Guid))
            {
                key.Properties[0].ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
            }
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(10, 2);
        configurationBuilder.Properties<string>().HaveMaxLength(256);

        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>().HaveColumnType("datetime2");
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>().HaveColumnType("datetime2");

        configurationBuilder.Properties<MuseumType>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<VisitSessionStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ReservationStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<PaymentStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<TicketStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<TicketScanResult>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<DayOfWeek>().HaveConversion<byte>();
    }

    /// <summary>Las fechas se guardan en UTC y se leen con <see cref="DateTimeKind.Utc"/>.</summary>
    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private sealed class NullableUtcDateTimeConverter() : ValueConverter<DateTime?, DateTime?>(
        value => value == null ? null : value.Value.Kind == DateTimeKind.Utc ? value : value.Value.ToUniversalTime(),
        value => value == null ? null : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc));
}
