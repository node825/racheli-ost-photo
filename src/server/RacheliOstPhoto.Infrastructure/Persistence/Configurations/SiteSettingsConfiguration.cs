using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RacheliOstPhoto.Domain.SiteSettings;

namespace RacheliOstPhoto.Infrastructure.Persistence.Configurations;

public sealed class SiteSettingsConfiguration : IEntityTypeConfiguration<SiteSettings>
{
    public void Configure(EntityTypeBuilder<SiteSettings> builder)
    {
        builder.ToTable("SiteSettings");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.PhotographerNameHe).HasMaxLength(SiteSettings.NameMaxLength).IsRequired();
        builder.Property(s => s.PhotographerNameEn).HasMaxLength(SiteSettings.NameMaxLength).IsRequired();
        builder.Property(s => s.TaglineHe).HasMaxLength(SiteSettings.TaglineMaxLength).IsRequired();
        builder.Property(s => s.TaglineEn).HasMaxLength(SiteSettings.TaglineMaxLength).IsRequired();
        builder.Property(s => s.AboutHe).HasMaxLength(SiteSettings.AboutMaxLength).IsRequired();
        builder.Property(s => s.AboutEn).HasMaxLength(SiteSettings.AboutMaxLength).IsRequired();
        builder.Property(s => s.Phone).HasMaxLength(SiteSettings.PhoneMaxLength).IsRequired();
        builder.Property(s => s.WhatsAppNumber).HasMaxLength(SiteSettings.PhoneMaxLength).IsRequired();
        builder.Property(s => s.Email).HasMaxLength(SiteSettings.EmailMaxLength).IsRequired();
        builder.Property(s => s.Instagram).HasMaxLength(SiteSettings.InstagramMaxLength).IsRequired();
        builder.Property(s => s.ServiceAreaHe).HasMaxLength(SiteSettings.ServiceAreaMaxLength).IsRequired();
        builder.Property(s => s.ServiceAreaEn).HasMaxLength(SiteSettings.ServiceAreaMaxLength).IsRequired();

        // Stored as a JSON array in one column (EF Core primitive collection), written through the backing field.
        builder.PrimitiveCollection(s => s.HeroPhotoIds)
            .HasField("_heroPhotoIds")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
