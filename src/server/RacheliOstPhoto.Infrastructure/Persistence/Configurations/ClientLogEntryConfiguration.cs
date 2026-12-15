using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RacheliOstPhoto.Domain.ClientLogs;

namespace RacheliOstPhoto.Infrastructure.Persistence.Configurations;

public sealed class ClientLogEntryConfiguration : IEntityTypeConfiguration<ClientLogEntry>
{
    public void Configure(EntityTypeBuilder<ClientLogEntry> builder)
    {
        builder.ToTable("ClientLogEntries");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Message).HasMaxLength(ClientLogEntry.MessageMaxLength).IsRequired();
        builder.Property(e => e.Url).HasMaxLength(ClientLogEntry.UrlMaxLength).IsRequired();
        builder.Property(e => e.UserAgent).HasMaxLength(ClientLogEntry.UserAgentMaxLength).IsRequired();
        builder.Property(e => e.CorrelationId).HasMaxLength(ClientLogEntry.CorrelationIdMaxLength).IsRequired();

        builder.HasIndex(e => e.OccurredAt);
    }
}
