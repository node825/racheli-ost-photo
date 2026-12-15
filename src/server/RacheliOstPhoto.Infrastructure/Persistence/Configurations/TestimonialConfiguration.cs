using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Infrastructure.Persistence.Configurations;

public sealed class TestimonialConfiguration : IEntityTypeConfiguration<Testimonial>
{
    public void Configure(EntityTypeBuilder<Testimonial> builder)
    {
        builder.ToTable("Testimonials");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.AuthorName).HasMaxLength(Testimonial.AuthorNameMaxLength).IsRequired();
        builder.Property(t => t.TextHe).HasMaxLength(Testimonial.TextMaxLength).IsRequired();
        builder.Property(t => t.TextEn).HasMaxLength(Testimonial.TextMaxLength).IsRequired();

        builder.HasOne<Photo>()
            .WithMany()
            .HasForeignKey(t => t.PhotoId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(t => new { t.IsPublished, t.SortOrder });
    }
}
