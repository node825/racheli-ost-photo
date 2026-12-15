using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Infrastructure.Persistence.Configurations;

public sealed class BookingRequestConfiguration : IEntityTypeConfiguration<BookingRequest>
{
    public void Configure(EntityTypeBuilder<BookingRequest> builder)
    {
        builder.ToTable("BookingRequests");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.ReferenceCode).HasMaxLength(BookingRequest.ReferenceCodeMaxLength).IsRequired();
        builder.HasIndex(b => b.ReferenceCode).IsUnique();

        builder.Property(b => b.FullName).HasMaxLength(BookingRequest.FullNameMaxLength).IsRequired();
        builder.Property(b => b.Phone).HasMaxLength(BookingRequest.PhoneMaxLength).IsRequired();
        builder.Property(b => b.Email).HasMaxLength(BookingRequest.EmailMaxLength);
        builder.Property(b => b.ChildrenAges).HasMaxLength(BookingRequest.ChildrenAgesMaxLength);
        builder.Property(b => b.Message).HasMaxLength(BookingRequest.MessageMaxLength);
        builder.Property(b => b.AdminNotes).HasMaxLength(BookingRequest.AdminNotesMaxLength);

        builder.HasOne<Package>()
            .WithMany()
            .HasForeignKey(b => b.PackageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(b => new { b.Status, b.CreatedAt });
    }
}
