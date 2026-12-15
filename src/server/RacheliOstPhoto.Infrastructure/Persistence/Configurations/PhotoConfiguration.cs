using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Infrastructure.Persistence.Configurations;

public sealed class PhotoConfiguration : IEntityTypeConfiguration<Photo>
{
    public void Configure(EntityTypeBuilder<Photo> builder)
    {
        builder.ToTable("Photos");
        builder.HasKey(p => p.Id);

        builder.HasIndex(p => p.StorageKey).IsUnique();

        builder.Property(p => p.OriginalFileName).HasMaxLength(Photo.FileNameMaxLength);
        builder.Property(p => p.AltHe).HasMaxLength(Photo.AltMaxLength).IsRequired();
        builder.Property(p => p.AltEn).HasMaxLength(Photo.AltMaxLength).IsRequired();
        builder.Property(p => p.DominantColorHex).HasMaxLength(7).IsRequired();

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.CategoryId, p.IsPublished, p.SortOrder });
        builder.HasIndex(p => new { p.IsPublished, p.IsFeatured });
    }
}
