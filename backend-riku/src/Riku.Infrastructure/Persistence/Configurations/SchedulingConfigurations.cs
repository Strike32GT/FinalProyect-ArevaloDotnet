using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Riku.Domain.Catalog;
using Riku.Domain.Scheduling;

namespace Riku.Infrastructure.Persistence.Configurations;

internal sealed class VisitSessionConfiguration : IEntityTypeConfiguration<VisitSession>
{
    public void Configure(EntityTypeBuilder<VisitSession> builder)
    {
        builder.ToTable("VisitSessions", table =>
        {
            table.HasCheckConstraint("CK_VisitSessions_Capacity", "[Capacity] > 0");
            table.HasCheckConstraint("CK_VisitSessions_ReservedCapacity", "[ReservedCapacity] >= 0 AND [ReservedCapacity] <= [Capacity]");
            table.HasCheckConstraint("CK_VisitSessions_TimeRange", "[EndsAt] > [StartsAt]");
        });

        builder.HasKey(session => session.Id);
        builder.Property(session => session.RowVersion).IsRowVersion();

        builder.HasOne<Museum>()
            .WithMany()
            .HasForeignKey(session => session.MuseumId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(session => new { session.MuseumId, session.VisitDate, session.StartsAt });
    }
}

internal sealed class TicketTypeConfiguration : IEntityTypeConfiguration<TicketType>
{
    public void Configure(EntityTypeBuilder<TicketType> builder)
    {
        builder.ToTable("TicketTypes", table =>
        {
            table.HasCheckConstraint("CK_TicketTypes_AgeRange", "[MinAge] IS NULL OR [MaxAge] IS NULL OR [MinAge] <= [MaxAge]");
        });

        builder.HasKey(type => type.Id);
        builder.Property(type => type.Name).HasMaxLength(100).IsRequired();
        builder.Property(type => type.Description).HasMaxLength(250).IsRequired();

        builder.HasOne<Museum>()
            .WithMany()
            .HasForeignKey(type => type.MuseumId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(type => new { type.MuseumId, type.Name }).IsUnique();

        builder.HasMany(type => type.Prices)
            .WithOne()
            .HasForeignKey(price => price.TicketTypeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(type => type.Prices).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class TicketPriceConfiguration : IEntityTypeConfiguration<TicketPrice>
{
    public void Configure(EntityTypeBuilder<TicketPrice> builder)
    {
        builder.ToTable("TicketPrices", table =>
        {
            table.HasCheckConstraint("CK_TicketPrices_Amount", "[Amount] >= 0");
            table.HasCheckConstraint("CK_TicketPrices_ValidRange", "[ValidTo] IS NULL OR [ValidTo] >= [ValidFrom]");
        });

        builder.HasKey(price => price.Id);
        builder.Property(price => price.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false).IsRequired();
        builder.HasIndex(price => new { price.TicketTypeId, price.ValidFrom, price.ValidTo });
    }
}
