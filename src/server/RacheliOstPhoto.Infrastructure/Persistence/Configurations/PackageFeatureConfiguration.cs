using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Infrastructure.Persistence.Configurations;

public sealed class PackageFeatureConfiguration : IEntityTypeConfiguration<PackageFeature>
{
    public void Configure(EntityTypeBuilder<PackageFeature> builder)
    {
        builder.ToTable("PackageFeatures");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.TextHe).HasMaxLength(PackageFeature.TextMaxLength).IsRequired();
        builder.Property(f => f.TextEn).HasMaxLength(PackageFeature.TextMaxLength).IsRequired();

        builder.HasIndex(f => new { f.PackageId, f.SortOrder });
    }
}
