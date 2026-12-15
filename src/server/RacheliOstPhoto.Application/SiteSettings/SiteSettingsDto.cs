using RacheliOstPhoto.Application.Common.Localization;
using RacheliOstPhoto.Application.Photos;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.SiteSettings;

/// <summary>
/// Site-wide content and contact details. Resolved texts for the public site, the raw He/En pairs for the admin
/// editor, the hero photos (published only) in display order and the optional page background photo.
/// </summary>
public sealed record SiteSettingsDto(
    string PhotographerName,
    string Tagline,
    string About,
    string ServiceArea,
    string Phone,
    string WhatsAppNumber,
    string Email,
    string Instagram,
    string PhotographerNameHe,
    string PhotographerNameEn,
    string TaglineHe,
    string TaglineEn,
    string AboutHe,
    string AboutEn,
    string ServiceAreaHe,
    string ServiceAreaEn,
    IReadOnlyList<Guid> HeroPhotoIds,
    IReadOnlyList<PhotoDto> HeroPhotos,
    Guid? BackgroundPhotoId,
    PhotoDto? BackgroundPhoto);

internal static class SiteSettingsMappings
{
    public static SiteSettingsDto ToDto(this Domain.SiteSettings.SiteSettings settings, Language language, IReadOnlyList<PhotoDto> heroPhotos, PhotoDto? backgroundPhoto) =>
        new(
            language.Pick(settings.PhotographerNameHe, settings.PhotographerNameEn),
            language.Pick(settings.TaglineHe, settings.TaglineEn),
            language.Pick(settings.AboutHe, settings.AboutEn),
            language.Pick(settings.ServiceAreaHe, settings.ServiceAreaEn),
            settings.Phone,
            settings.WhatsAppNumber,
            settings.Email,
            settings.Instagram,
            settings.PhotographerNameHe,
            settings.PhotographerNameEn,
            settings.TaglineHe,
            settings.TaglineEn,
            settings.AboutHe,
            settings.AboutEn,
            settings.ServiceAreaHe,
            settings.ServiceAreaEn,
            settings.HeroPhotoIds,
            heroPhotos,
            backgroundPhoto?.Id,
            backgroundPhoto);
}
