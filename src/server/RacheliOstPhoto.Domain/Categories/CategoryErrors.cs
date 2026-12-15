using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Categories;

public static class CategoryErrors
{
    public static readonly Error NotFound =
        Error.NotFound("category.not_found", "The category was not found.");

    public static readonly Error InvalidSlug =
        Error.Validation("category.slug.invalid", "A slug may contain only lowercase letters, digits and hyphens.");

    public static readonly Error SlugTaken =
        Error.Conflict("category.slug.taken", "Another category already uses this slug.");

    public static readonly Error HasPublishedPhotos =
        Error.Conflict("category.has_published_photos", "A category with published photos cannot be deleted; deactivate it instead.");

    public static readonly Error HasPhotos =
        Error.Conflict("category.has_photos", "Move or delete the category's photos before deleting it.");

    public static readonly Error CoverPhotoInvalid =
        Error.Validation("category.cover.invalid", "The cover photo must be a photo of this category.");
}
