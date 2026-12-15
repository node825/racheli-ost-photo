using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Photos.Queries;

/// <summary>Published photos, optionally limited to one active category, paged and ordered by sort order.</summary>
public sealed record GetPublishedPhotosQuery(string? CategorySlug, Paging Paging, Language Language)
    : IRequest<Result<PagedResult<PhotoDto>>>;

internal sealed class GetPublishedPhotosValidator : AbstractValidator<GetPublishedPhotosQuery>
{
    public GetPublishedPhotosValidator()
    {
        RuleFor(query => query.CategorySlug)
            .Must(slug => slug is null || Slugs.IsValid(slug))
            .WithErrorCode("category.slug.invalid");
    }
}

internal sealed class GetPublishedPhotosHandler(IAppDbContext db)
    : IRequestHandler<GetPublishedPhotosQuery, Result<PagedResult<PhotoDto>>>
{
    public async Task<Result<PagedResult<PhotoDto>>> Handle(GetPublishedPhotosQuery request, CancellationToken cancellationToken)
    {
        var paging = request.Paging.Normalized();
        var photos = db.Photos.Where(photo => photo.IsPublished);

        if (request.CategorySlug is not null)
        {
            var category = await db.Categories
                .FirstOrDefaultAsync(c => c.Slug == request.CategorySlug && c.IsActive, cancellationToken);

            if (category is null)
            {
                return Result.Failure<PagedResult<PhotoDto>>(CategoryErrors.NotFound);
            }

            var categoryId = category.Id;
            photos = photos.Where(photo => photo.CategoryId == categoryId);
        }
        else
        {
            var activeCategoryIds = await db.Categories
                .Where(c => c.IsActive)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);

            photos = photos.Where(photo => activeCategoryIds.Contains(photo.CategoryId));
        }

        var totalCount = await photos.CountAsync(cancellationToken);

        var items = await photos
            .OrderBy(photo => photo.SortOrder)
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
}
