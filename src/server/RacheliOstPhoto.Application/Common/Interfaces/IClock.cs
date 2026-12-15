namespace RacheliOstPhoto.Application.Common.Interfaces;

/// <summary>The current time, injected so handlers and tests never read the system clock directly.</summary>
public interface IClock
{
    DateTime UtcNow { get; }

    DateOnly TodayUtc { get; }
}
