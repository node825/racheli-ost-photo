using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Infrastructure.Persistence.Configurations;

public sealed class FaqItemConfiguration : IEntityTypeConfiguration<FaqItem>
{
    public void Configure(EntityTypeBuilder<FaqItem> builder)
    {
        builder.ToTable("FaqItems");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.QuestionHe).HasMaxLength(FaqItem.QuestionMaxLength).IsRequired();
        builder.Property(f => f.QuestionEn).HasMaxLength(FaqItem.QuestionMaxLength).IsRequired();
        builder.Property(f => f.AnswerHe).HasMaxLength(FaqItem.AnswerMaxLength).IsRequired();
        builder.Property(f => f.AnswerEn).HasMaxLength(FaqItem.AnswerMaxLength).IsRequired();

        builder.HasIndex(f => new { f.Section, f.SortOrder });
    }
}
