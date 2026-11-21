using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Riku.Domain.Administration;
using Riku.Domain.Identity;
using Riku.Domain.Reservations;
using Riku.Domain.Ticketing;

namespace Riku.Infrastructure.Persistence.Configurations;

internal sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("Tickets");
        builder.HasKey(ticket => ticket.Id);
        builder.Property(ticket => ticket.Code).HasMaxLength(80).IsRequired();

        // Evita que dos puntos de acceso acepten la misma entrada al mismo tiempo.
        builder.Property(ticket => ticket.Status).IsConcurrencyToken();

        builder.HasOne<ReservationItem>()
            .WithMany()
            .HasForeignKey(ticket => ticket.ReservationItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ticket => ticket.Code).IsUnique();

        builder.HasMany(ticket => ticket.Scans)
            .WithOne()
            .HasForeignKey(scan => scan.TicketId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(ticket => ticket.Scans).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class TicketScanConfiguration : IEntityTypeConfiguration<TicketScan>
{
    public void Configure(EntityTypeBuilder<TicketScan> builder)
    {
        builder.ToTable("TicketScans");
        builder.HasKey(scan => scan.Id);
        builder.Property(scan => scan.Notes).HasMaxLength(500);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(scan => scan.ScannedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(scan => new { scan.TicketId, scan.ScannedAt });
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(log => log.Id);
        builder.Property(log => log.Id).UseIdentityColumn();
        builder.Property(log => log.EntityName).HasMaxLength(100).IsRequired();
        builder.Property(log => log.EntityId).HasMaxLength(100).IsRequired();
        builder.Property(log => log.Action).HasMaxLength(50).IsRequired();
        builder.Property(log => log.OldValues).HasMaxLength(-1).HasColumnType("nvarchar(max)");
        builder.Property(log => log.NewValues).HasMaxLength(-1).HasColumnType("nvarchar(max)");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(log => log.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(log => log.CreatedAt);
        builder.HasIndex(log => new { log.EntityName, log.EntityId });
    }
}
