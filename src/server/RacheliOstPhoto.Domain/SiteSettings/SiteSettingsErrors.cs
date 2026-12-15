using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.SiteSettings;

public static class SiteSettingsErrors
{
    public static readonly Error NotFound =
        Error.NotFound("settings.not_found", "Site settings have not been created yet.");

    public static readonly Error HeroCountInvalid =
        Error.Validation("settings.hero.count_invalid", "Choose between two and four hero photos, or none.");

    public static readonly Error HeroPhotoUnpublished =
        Error.Validation("settings.hero.photo_unpublished", "Hero photos must be published photos.");

    public static readonly Error BackgroundPhotoUnpublished =
        Error.Validation("settings.background.photo_unpublished", "The background photo must be a published photo.");
}
