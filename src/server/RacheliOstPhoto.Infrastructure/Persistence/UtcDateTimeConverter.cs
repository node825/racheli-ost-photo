using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace RacheliOstPhoto.Infrastructure.Persistence;

/// <summary>
/// SQLite stores DateTime as text without a kind. Every value in this system is UTC, so the converter
/// normalises to UTC on write and restores <see cref="DateTimeKind.Utc"/> on read.
/// </summary>
internal sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(
            value => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }
}
