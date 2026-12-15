using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Photos;

public static class PhotoErrors
{
    public static readonly Error NotFound =
        Error.NotFound("photo.not_found", "The photo was not found.");

    public static readonly Error CategoryInactive =
        Error.Conflict("photo.category_inactive", "A photo cannot be published while its category is inactive.");

    public static readonly Error InvalidImage =
        Error.Validation("photo.invalid_image", "The file is not a JPEG, PNG or WebP image that can be decoded.");
}
