using RacheliOstPhoto.Application.Common.Interfaces;

namespace RacheliOstPhoto.Application.Tests.Fakes;

/// <summary>A clock frozen at one instant, so date rules can be tested against "today" without waiting for midnight.</summary>
internal sealed class FakeClock(DateTime utcNow) : IClock
{
    /// <summary>A fixed mid-day instant; tests that care about the date use <see cref="TodayUtc"/>.</summary>
    public static FakeClock At(int year, int month, int day) =>
        new(new DateTime(year, month, day, 12, 0, 0, DateTimeKind.Utc));

    public DateTime UtcNow { get; } = utcNow;

    public DateOnly TodayUtc => DateOnly.FromDateTime(UtcNow);
}
