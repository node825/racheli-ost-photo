using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Packages;

public static class PackageErrors
{
    public static readonly Error NotFound =
        Error.NotFound("package.not_found", "The package was not found.");

    public static readonly Error InvalidSlug =
        Error.Validation("package.slug.invalid", "A slug may contain only lowercase letters, digits and hyphens.");

    public static readonly Error SlugTaken =
        Error.Conflict("package.slug.taken", "Another package already uses this slug.");

    public static readonly Error PriceNotPositive =
        Error.Validation("package.price.not_positive", "The price must be greater than zero.");

    public static readonly Error IncludedPhotosTooFew =
        Error.Validation("package.included_photos.too_few", "A package includes at least one edited photo.");

    public static readonly Error DurationTooShort =
        Error.Validation("package.duration.too_short", "A session lasts at least 15 minutes.");
}
