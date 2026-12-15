using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Infrastructure.Persistence.Configurations;

public sealed class PackageConfiguration : IEntityTypeConfiguration<Package>
{
    public void Configure(EntityTypeBuilder<Package> builder)
    {
        builder.ToTable("Packages");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Slug).HasMaxLength(Slugs.MaxLength).IsRequired();
        builder.HasIndex(p => p.Slug).IsUnique();

        builder.Property(p => p.NameHe).HasMaxLength(Package.NameMaxLength).IsRequired();
        builder.Property(p => p.NameEn).HasMaxLength(Package.NameMaxLength).IsRequired();
        builder.Property(p => p.DescriptionHe).HasMaxLength(Package.DescriptionMaxLength).IsRequired();
        builder.Property(p => p.DescriptionEn).HasMaxLength(Package.DescriptionMaxLength).IsRequired();
        builder.Property(p => p.PriceIls).HasPrecision(18, 2);

        // Features are owned by the package: loaded with it, deleted with it, written through the backing field.
        builder.HasMany(p => p.Features)
            .WithOne()
            .HasForeignKey(f => f.PackageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Features)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();

        builder.HasIndex(p => p.SortOrder);
    }
}
