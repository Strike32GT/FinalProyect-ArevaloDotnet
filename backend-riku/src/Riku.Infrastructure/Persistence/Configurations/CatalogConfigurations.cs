using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Riku.Domain.Catalog;

namespace Riku.Infrastructure.Persistence.Configurations;

internal sealed class MuseumConfiguration : IEntityTypeConfiguration<Museum>
{
    public void Configure(EntityTypeBuilder<Museum> builder)
    {
        builder.ToTable("Museums", table =>
        {
            table.HasCheckConstraint("CK_Museums_Latitude", "[Latitude] IS NULL OR ([Latitude] >= -90 AND [Latitude] <= 90)");
            table.HasCheckConstraint("CK_Museums_Longitude", "[Longitude] IS NULL OR ([Longitude] >= -180 AND [Longitude] <= 180)");
        });

        builder.HasKey(museum => museum.Id);
        builder.Property(museum => museum.Name).HasMaxLength(200).IsRequired();
        builder.Property(museum => museum.Slug).HasMaxLength(220).IsRequired();
        builder.Property(museum => museum.Description).HasMaxLength(-1).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(museum => museum.Address).HasMaxLength(300).IsRequired();
        builder.Property(museum => museum.District).HasMaxLength(100).IsRequired();
        builder.Property(museum => museum.City).HasMaxLength(100).IsRequired();
        builder.Property(museum => museum.Latitude).HasPrecision(9, 6);
        builder.Property(museum => museum.Longitude).HasPrecision(9, 6);

        builder.HasIndex(museum => museum.Slug).IsUnique();
        builder.HasIndex(museum => new { museum.IsActive, museum.Name });

        builder.HasMany(museum => museum.Images)
            .WithOne()
            .HasForeignKey(image => image.MuseumId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(museum => museum.Images).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(museum => museum.OpeningHours)
            .WithOne()
            .HasForeignKey(hour => hour.MuseumId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(museum => museum.OpeningHours).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class MuseumImageConfiguration : IEntityTypeConfiguration<MuseumImage>
{
    public void Configure(EntityTypeBuilder<MuseumImage> builder)
    {
        builder.ToTable("MuseumImages");
        builder.HasKey(image => image.Id);
        builder.Property(image => image.Url).HasMaxLength(2048).IsRequired();
        builder.Property(image => image.AltText).HasMaxLength(250).IsRequired();
        builder.HasIndex(image => new { image.MuseumId, image.DisplayOrder });
    }
}

internal sealed class OpeningHourConfiguration : IEntityTypeConfiguration<OpeningHour>
{
    public void Configure(EntityTypeBuilder<OpeningHour> builder)
    {
        builder.ToTable("OpeningHours", table =>
        {
            table.HasCheckConstraint("CK_OpeningHours_DayOfWeek", "[DayOfWeek] BETWEEN 0 AND 6");
            table.HasCheckConstraint(
                "CK_OpeningHours_Range",
                "[IsClosed] = 1 OR ([OpensAt] IS NOT NULL AND [ClosesAt] IS NOT NULL AND [OpensAt] < [ClosesAt])");
        });

        builder.HasKey(hour => hour.Id);
        builder.Property(hour => hour.DayOfWeek).HasColumnType("tinyint");
        builder.HasIndex(hour => new { hour.MuseumId, hour.DayOfWeek }).IsUnique();
    }
}
