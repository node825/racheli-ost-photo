using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.BookingRequests;
using RacheliOstPhoto.Application.BookingRequests.Queries;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Dashboard;

/// <summary>The numbers on the admin dashboard and the five most recent requests.</summary>
public sealed record DashboardSummaryDto(
    int NewRequests,
    int RequestsThisMonth,
    int UnpublishedPhotos,
    int PublishedPhotos,
    int TotalPhotos,
    IReadOnlyList<BookingRequestDto> LatestRequests);

public sealed record GetDashboardSummaryQuery(Language Language) : IRequest<Result<DashboardSummaryDto>>;

internal sealed class GetDashboardSummaryHandler(IAppDbContext db, IClock clock) : IRequestHandler<GetDashboardSummaryQuery, Result<DashboardSummaryDto>>
{
    private const int LatestCount = 5;

    public async Task<Result<DashboardSummaryDto>> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var newRequests = await db.BookingRequests.CountAsync(booking => booking.Status == BookingStatus.New, cancellationToken);
        var requestsThisMonth = await db.BookingRequests.CountAsync(booking => booking.CreatedAt >= monthStart, cancellationToken);
        var publishedPhotos = await db.Photos.CountAsync(photo => photo.IsPublished, cancellationToken);
        var totalPhotos = await db.Photos.CountAsync(cancellationToken);

        var latest = await db.BookingRequests
            .OrderByDescending(booking => booking.CreatedAt)
            .Take(LatestCount)
            .ToListAsync(cancellationToken);

        var packageNames = await PackageNames.LoadAsync(db, request.Language, cancellationToken);

        var summary = new DashboardSummaryDto(
            newRequests,
            requestsThisMonth,
            totalPhotos - publishedPhotos,
            publishedPhotos,
            totalPhotos,
            latest.Select(booking => booking.ToDto(packageNames.GetValueOrDefault(booking.PackageId ?? Guid.Empty))).ToList());

        return Result.Success(summary);
    }
}
