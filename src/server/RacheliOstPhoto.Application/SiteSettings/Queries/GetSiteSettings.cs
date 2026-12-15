using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Photos;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.SiteSettings;

namespace RacheliOstPhoto.Application.SiteSettings.Queries;

public sealed record GetSiteSettingsQuery(Language Language) : IRequest<Result<SiteSettingsDto>>;

internal sealed class GetSiteSettingsHandler(IAppDbContext db) : IRequestHandler<GetSiteSettingsQuery, Result<SiteSettingsDto>>
{
    public async Task<Result<SiteSettingsDto>> Handle(GetSiteSettingsQuery request, CancellationToken cancellationToken)
    {
        var settings = await db.SiteSettings.FirstOrDefaultAsync(cancellationToken);

        if (settings is null)
        {
            return Result.Failure<SiteSettingsDto>(SiteSettingsErrors.NotFound);
        }

        var heroPhotos = await LoadHeroPhotosAsync(db, settings.HeroPhotoIds, request.Language, cancellationToken);
        var backgroundPhoto = await LoadBackgroundPhotoAsync(db, settings.BackgroundPhotoId, request.Language, cancellationToken);
        return Result.Success(settings.ToDto(request.Language, heroPhotos, backgroundPhoto));
    }

    /// <summary>Hero photos in the order the admin chose them, skipping any that are no longer published.</summary>
    internal static async Task<IReadOnlyList<PhotoDto>> LoadHeroPhotosAsync(
        IAppDbContext db,
        IReadOnlyList<Guid> heroPhotoIds,
        Language language,
        CancellationToken cancellationToken)
    {
        if (heroPhotoIds.Count == 0)
        {
            return [];
        }

        var ids = heroPhotoIds.ToList();
        var photos = await db.Photos
            .Where(photo => photo.IsPublished && ids.Contains(photo.Id))
            .ToListAsync(cancellationToken);

        var byId = photos.ToDictionary(photo => photo.Id);

        return ids
            .Where(byId.ContainsKey)
            .Select(id => byId[id].ToDto(language))
            .ToList();
    }

    /// <summary>The background photo, or null when none is chosen or it is no longer published.</summary>
    internal static async Task<PhotoDto?> LoadBackgroundPhotoAsync(
        IAppDbContext db,
        Guid? backgroundPhotoId,
        Language language,
        CancellationToken cancellationToken)
    {
        if (backgroundPhotoId is not { } id)
        {
            return null;
        }

        var photo = await db.Photos.FirstOrDefaultAsync(p => p.IsPublished && p.Id == id, cancellationToken);
        return photo?.ToDto(language);
    }
}
