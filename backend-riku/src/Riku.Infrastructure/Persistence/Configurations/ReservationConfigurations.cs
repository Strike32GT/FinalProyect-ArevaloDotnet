using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Riku.Domain.Identity;
using Riku.Domain.Reservations;
using Riku.Domain.Scheduling;

namespace Riku.Infrastructure.Persistence.Configurations;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations", table =>
        {
            table.HasCheckConstraint("CK_Reservations_TotalAmount", "[TotalAmount] >= 0");
        });

        builder.HasKey(reservation => reservation.Id);
        builder.Property(reservation => reservation.Code).HasMaxLength(32).IsRequired();
        builder.Property(reservation => reservation.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false).IsRequired();
        builder.Property(reservation => reservation.RowVersion).IsRowVersion();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(reservation => reservation.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<VisitSession>()
            .WithMany()
            .HasForeignKey(reservation => reservation.VisitSessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(reservation => reservation.Code).IsUnique();
        builder.HasIndex(reservation => new { reservation.UserId, reservation.CreatedAt });
        builder.HasIndex(reservation => new { reservation.VisitSessionId, reservation.Status });
        builder.HasIndex(reservation => new { reservation.Status, reservation.ExpiresAt });

        builder.HasMany(reservation => reservation.Items)
            .WithOne()
            .HasForeignKey(item => item.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(reservation => reservation.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne(reservation => reservation.Payment)
            .WithOne()
            .HasForeignKey<Payment>(payment => payment.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ReservationItemConfiguration : IEntityTypeConfiguration<ReservationItem>
{
    public void Configure(EntityTypeBuilder<ReservationItem> builder)
    {
        builder.ToTable("ReservationItems", table =>
        {
            table.HasCheckConstraint("CK_ReservationItems_Quantity", "[Quantity] > 0");
            table.HasCheckConstraint("CK_ReservationItems_UnitPrice", "[UnitPrice] >= 0");
            table.HasCheckConstraint("CK_ReservationItems_Subtotal", "[Subtotal] >= 0");
        });

        builder.HasKey(item => item.Id);

        builder.HasOne<TicketType>()
            .WithMany()
            .HasForeignKey(item => item.TicketTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", table =>
        {
            table.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0");
        });

        builder.HasKey(payment => payment.Id);
        builder.Property(payment => payment.Method).HasMaxLength(30).IsRequired();
        builder.Property(payment => payment.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false).IsRequired();
        builder.Property(payment => payment.Reference).HasMaxLength(100).IsRequired();
        builder.HasIndex(payment => payment.ReservationId).IsUnique();
        builder.HasIndex(payment => payment.Reference).IsUnique();
    }
}
