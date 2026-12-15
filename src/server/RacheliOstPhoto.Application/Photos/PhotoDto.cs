using RacheliOstPhoto.Application.Common.Localization;
using RacheliOstPhoto.Application.Common.Media;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Photos;

/// <summary>
/// A photo as the API exposes it. <see cref="Alt"/> is resolved for the requested language; the raw pair is kept
/// for the admin editor. <see cref="Urls"/> are relative paths to the three WebP variants.
/// </summary>
public sealed record PhotoDto(
    Guid Id,
    string Alt,
    string AltHe,
    string AltEn,
    int Width,
    int Height,
    string DominantColorHex,
    Guid CategoryId,
    int SortOrder,
    bool IsPublished,
    bool IsFeatured,
    DateOnly? TakenAt,
    PhotoUrls Urls);

internal static class PhotoMappings
{
    public static PhotoDto ToDto(this Photo photo, Language language) =>
        new(
            photo.Id,
            language.Pick(photo.AltHe, photo.AltEn),
            photo.AltHe,
            photo.AltEn,
            photo.Width,
            photo.Height,
            photo.DominantColorHex,
            photo.CategoryId,
            photo.SortOrder,
            photo.IsPublished,
            photo.IsFeatured,
            photo.TakenAt,
            PhotoUrls.For(photo.StorageKey));
}
