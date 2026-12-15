using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Localization;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.BookingRequests.Queries;

/// <summary>Admin list of booking requests, newest first by default, filtered by status.</summary>
public sealed record GetBookingRequestsQuery(BookingStatus? Status, Paging Paging, SortSpec? Sort, Language Language)
    : IRequest<Result<PagedResult<BookingRequestDto>>>;

internal sealed class GetBookingRequestsValidator : AbstractValidator<GetBookingRequestsQuery>
{
    public GetBookingRequestsValidator()
    {
        RuleFor(query => query.Status).IsInEnum().WithErrorCode("validation.invalid_option").When(query => query.Status.HasValue);
    }
}

internal sealed class GetBookingRequestsHandler(IAppDbContext db)
    : IRequestHandler<GetBookingRequestsQuery, Result<PagedResult<BookingRequestDto>>>
{
    public async Task<Result<PagedResult<BookingRequestDto>>> Handle(GetBookingRequestsQuery request, CancellationToken cancellationToken)
    {
        var paging = request.Paging.Normalized();
        var requests = db.BookingRequests;

        if (request.Status is { } status)
        {
            requests = requests.Where(booking => booking.Status == status);
        }

        var totalCount = await requests.CountAsync(cancellationToken);

        var items = await ApplySort(requests, request.Sort)
            .ThenBy(booking => booking.Id)
            .Skip(paging.Skip)
            .Take(paging.PageSize)
            .ToListAsync(cancellationToken);

        var packageNames = await PackageNames.LoadAsync(db, request.Language, cancellationToken);

        var page = new PagedResult<BookingRequestDto>(
            items.Select(booking => booking.ToDto(packageNames.GetValueOrDefault(booking.PackageId ?? Guid.Empty))).ToList(),
            paging.Page,
            paging.PageSize,
            totalCount);

        return Result.Success(page);
    }

    private static IOrderedQueryable<BookingRequest> ApplySort(IQueryable<BookingRequest> requests, SortSpec? sort) =>
        (sort?.Field.ToLowerInvariant(), sort?.Descending ?? true) switch
        {
            ("preferreddate", true) => requests.OrderByDescending(booking => booking.PreferredDate),
            ("preferreddate", false) => requests.OrderBy(booking => booking.PreferredDate),
            ("status", true) => requests.OrderByDescending(booking => booking.Status),
            ("status", false) => requests.OrderBy(booking => booking.Status),
            (_, false) => requests.OrderBy(booking => booking.CreatedAt),
            _ => requests.OrderByDescending(booking => booking.CreatedAt),
        };
}

/// <summary>Package id to localised name, for the few packages that exist.</summary>
internal static class PackageNames
{
    public static async Task<Dictionary<Guid, string>> LoadAsync(IAppDbContext db, Language language, CancellationToken cancellationToken)
    {
        var packages = await db.Packages
            .Select(package => new { package.Id, package.NameHe, package.NameEn })
            .ToListAsync(cancellationToken);

        return packages.ToDictionary(package => package.Id, package => language.Pick(package.NameHe, package.NameEn));
    }
}
