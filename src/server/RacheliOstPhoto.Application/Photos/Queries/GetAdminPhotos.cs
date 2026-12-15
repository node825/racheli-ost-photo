using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Photos.Queries;

public enum PhotoStatusFilter
{
    All,
    Published,
    Unpublished,
}

/// <summary>Every photo for the admin grid, published or not, filtered by category and status, paged and sortable.</summary>
public sealed record GetAdminPhotosQuery(
    string? CategorySlug,
    PhotoStatusFilter Status,
    Paging Paging,
    SortSpec? Sort,
    Language Language) : IRequest<Result<PagedResult<PhotoDto>>>;

internal sealed class GetAdminPhotosValidator : AbstractValidator<GetAdminPhotosQuery>
{
    public GetAdminPhotosValidator()
    {
        RuleFor(query => query.CategorySlug).Must(slug => slug is null || Slugs.IsValid(slug)).WithErrorCode("category.slug.invalid");
        RuleFor(query => query.Status).IsInEnum().WithErrorCode("validation.invalid_option");
    }
}

internal sealed class GetAdminPhotosHandler(IAppDbContext db) : IRequestHandler<GetAdminPhotosQuery, Result<PagedResult<PhotoDto>>>
{
    public async Task<Result<PagedResult<PhotoDto>>> Handle(GetAdminPhotosQuery request, CancellationToken cancellationToken)
    {
        var paging = request.Paging.Normalized();
        var photos = db.Photos;

        if (request.CategorySlug is not null)
        {
            var category = await db.Categories.FirstOrDefaultAsync(c => c.Slug == request.CategorySlug, cancellationToken);

            if (category is null)
            {
                return Result.Failure<PagedResult<PhotoDto>>(CategoryErrors.NotFound);
            }

            var categoryId = category.Id;
            photos = photos.Where(photo => photo.CategoryId == categoryId);
        }

        photos = request.Status switch
        {
            PhotoStatusFilter.Published => photos.Where(photo => photo.IsPublished),
            PhotoStatusFilter.Unpublished => photos.Where(photo => !photo.IsPublished),
            _ => photos,
        };

        var totalCount = await photos.CountAsync(cancellationToken);

        var items = await ApplySort(photos, request.Sort)
            .ThenBy(photo => photo.Id)
            .Skip(paging.Skip)
            .Take(paging.PageSize)
            .ToListAsync(cancellationToken);

        var page = new PagedResult<PhotoDto>(
            items.Select(photo => photo.ToDto(request.Language)).ToList(),
            paging.Page,
            paging.PageSize,
            totalCount);

        return Result.Success(page);
    }

    private static IOrderedQueryable<Photo> ApplySort(IQueryable<Photo> photos, SortSpec? sort) =>
        (sort?.Field.ToLowerInvariant(), sort?.Descending ?? false) switch
        {
            ("createdat", true) => photos.OrderByDescending(photo => photo.CreatedAt),
            ("createdat", false) => photos.OrderBy(photo => photo.CreatedAt),
            ("takenat", true) => photos.OrderByDescending(photo => photo.TakenAt),
            ("takenat", false) => photos.OrderBy(photo => photo.TakenAt),
            (_, true) => photos.OrderByDescending(photo => photo.SortOrder),
            _ => photos.OrderBy(photo => photo.SortOrder),
        };
}
