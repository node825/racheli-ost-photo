using RacheliOstPhoto.Application.Common.Interfaces;

namespace RacheliOstPhoto.Infrastructure.Time;

/// <summary>The real clock. Tests substitute a fixed one.</summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;

    public DateOnly TodayUtc => DateOnly.FromDateTime(DateTime.UtcNow);
}
