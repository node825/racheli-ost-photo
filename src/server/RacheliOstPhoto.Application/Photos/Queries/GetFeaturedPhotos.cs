using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Photos.Queries;

/// <summary>Published and featured photos for the home page hero, in sort order.</summary>
public sealed record GetFeaturedPhotosQuery(Language Language) : IRequest<Result<IReadOnlyList<PhotoDto>>>;

internal sealed class GetFeaturedPhotosHandler(IAppDbContext db)
    : IRequestHandler<GetFeaturedPhotosQuery, Result<IReadOnlyList<PhotoDto>>>
{
    private const int MaxFeatured = 12;

    public async Task<Result<IReadOnlyList<PhotoDto>>> Handle(GetFeaturedPhotosQuery request, CancellationToken cancellationToken)
    {
        var activeCategoryIds = await db.Categories
            .Where(c => c.IsActive)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var photos = await db.Photos
            .Where(photo => photo.IsPublished && photo.IsFeatured && activeCategoryIds.Contains(photo.CategoryId))
            .OrderBy(photo => photo.SortOrder)
            .ThenBy(photo => photo.Id)
            .Take(MaxFeatured)
            .ToListAsync(cancellationToken);

        IReadOnlyList<PhotoDto> dtos = photos.Select(photo => photo.ToDto(request.Language)).ToList();
        return Result.Success(dtos);
    }
}
