using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Photos;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Categories.Queries;

/// <summary>
/// Turns categories into DTOs with photo counts and a cover: the chosen cover photo when it is published,
/// otherwise the first published photo of the category. Shared by the public and admin category queries.
/// </summary>
internal static class CategoryProjection
{
    public static async Task<IReadOnlyList<CategoryDto>> ToDtosAsync(
        IAppDbContext db,
        IReadOnlyList<Category> categories,
        Language language,
        CancellationToken cancellationToken)
    {
        if (categories.Count == 0)
        {
            return [];
        }

        var categoryIds = categories.Select(category => category.Id).ToList();

        var counts = await db.Photos
            .Where(photo => categoryIds.Contains(photo.CategoryId))
            .GroupBy(photo => photo.CategoryId)
            .Select(group => new
            {
                CategoryId = group.Key,
                Published = group.Sum(photo => photo.IsPublished ? 1 : 0),
                Total = group.Count(),
            })
            .ToListAsync(cancellationToken);

        var countsById = counts.ToDictionary(count => count.CategoryId);

        // Covers come from the published photos of these categories; at portfolio scale (tens of photos) one
        // query is simpler and cheaper than one grouped subquery per category.
        var publishedPhotos = await db.Photos
            .Where(photo => photo.IsPublished && categoryIds.Contains(photo.CategoryId))
            .OrderBy(photo => photo.SortOrder)
            .ThenBy(photo => photo.Id)
            .ToListAsync(cancellationToken);

        var publishedById = publishedPhotos.ToDictionary(photo => photo.Id);
        var firstPublishedByCategory = publishedPhotos
            .GroupBy(photo => photo.CategoryId)
            .ToDictionary(group => group.Key, group => group.First());

        return categories
            .Select(category =>
            {
                var cover = category.CoverPhotoId is { } coverId && publishedById.TryGetValue(coverId, out var chosen)
                    ? chosen
                    : firstPublishedByCategory.GetValueOrDefault(category.Id);

                var count = countsById.GetValueOrDefault(category.Id);

                return category.ToDto(language, cover?.ToDto(language), count?.Published ?? 0, count?.Total ?? 0);
            })
            .ToList();
    }
}
