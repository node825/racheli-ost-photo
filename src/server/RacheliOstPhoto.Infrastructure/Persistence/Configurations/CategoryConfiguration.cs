using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Slug).HasMaxLength(Slugs.MaxLength).IsRequired();
        builder.HasIndex(c => c.Slug).IsUnique();

        builder.Property(c => c.NameHe).HasMaxLength(Category.NameMaxLength).IsRequired();
        builder.Property(c => c.NameEn).HasMaxLength(Category.NameMaxLength).IsRequired();
        builder.Property(c => c.DescriptionHe).HasMaxLength(Category.DescriptionMaxLength).IsRequired();
        builder.Property(c => c.DescriptionEn).HasMaxLength(Category.DescriptionMaxLength).IsRequired();

        // CoverPhotoId is a soft reference: a foreign key here would create a Category <-> Photo cycle.
        builder.Property(c => c.CoverPhotoId);

        builder.HasIndex(c => c.SortOrder);
    }
}
