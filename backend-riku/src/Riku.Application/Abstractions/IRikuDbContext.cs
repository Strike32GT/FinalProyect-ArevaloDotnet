using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Riku.Domain.Administration;
using Riku.Domain.Catalog;
using Riku.Domain.Identity;
using Riku.Domain.Reservations;
using Riku.Domain.Scheduling;
using Riku.Domain.Ticketing;

namespace Riku.Application.Abstractions;

/// <summary>
/// Unidad de trabajo de Riku. <see cref="DbSet{TEntity}"/> ya cumple el rol de repositorio,
/// por lo que no se agrega un repositorio genérico encima.
/// </summary>
public interface IRikuDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRole> UserRoles { get; }

    DbSet<Museum> Museums { get; }
    DbSet<MuseumImage> MuseumImages { get; }
    DbSet<OpeningHour> OpeningHours { get; }

    DbSet<VisitSession> VisitSessions { get; }
    DbSet<TicketType> TicketTypes { get; }
    DbSet<TicketPrice> TicketPrices { get; }

    DbSet<Reservation> Reservations { get; }
    DbSet<ReservationItem> ReservationItems { get; }
    DbSet<Payment> Payments { get; }

    DbSet<Ticket> Tickets { get; }
    DbSet<TicketScan> TicketScans { get; }

    DbSet<AuditLog> AuditLogs { get; }
    DbSet<NewsArticle> NewsArticles { get; }

    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
