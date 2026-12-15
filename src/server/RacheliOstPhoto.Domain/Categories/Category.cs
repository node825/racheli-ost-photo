using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Categories;

/// <summary>
/// A gallery category such as "outdoor" or "first birthday". Photos belong to exactly one category.
/// <see cref="IsActive"/> controls whether its photos may be published; <see cref="IsListed"/> controls whether
/// it appears in gallery cards and chips (an active, unlisted category feeds the About page).
/// </summary>
public sealed class Category : Entity
{
    public const int NameMaxLength = 80;
    public const int DescriptionMaxLength = 600;

    private Category()
    {
        // EF Core materialisation.
    }

    private Category(
        string slug,
        string nameHe,
        string nameEn,
        string descriptionHe,
        string descriptionEn,
        int sortOrder,
        bool isActive,
        bool isListed)
    {
        Slug = slug;
        NameHe = nameHe;
        NameEn = nameEn;
        DescriptionHe = descriptionHe;
        DescriptionEn = descriptionEn;
        SortOrder = sortOrder;
        IsActive = isActive;
        IsListed = isListed;
    }

    /// <summary>Immutable after creation so public URLs never break.</summary>
    public string Slug { get; private set; } = string.Empty;

    public string NameHe { get; private set; } = string.Empty;

    public string NameEn { get; private set; } = string.Empty;

    public string DescriptionHe { get; private set; } = string.Empty;

    public string DescriptionEn { get; private set; } = string.Empty;

    public Guid? CoverPhotoId { get; private set; }

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsListed { get; private set; }

    public static Result<Category> Create(
        string slug,
        string nameHe,
        string nameEn,
        string descriptionHe,
        string descriptionEn,
        int sortOrder,
        bool isActive = true,
        bool isListed = true)
    {
        if (!Slugs.IsValid(slug))
        {
            return Result.Failure<Category>(CategoryErrors.InvalidSlug);
        }

        var category = new Category(
            slug,
            Ensure.NotEmpty(nameHe, nameof(nameHe), NameMaxLength),
            Ensure.NotEmpty(nameEn, nameof(nameEn), NameMaxLength),
            Ensure.Text(descriptionHe, nameof(descriptionHe), DescriptionMaxLength),
            Ensure.Text(descriptionEn, nameof(descriptionEn), DescriptionMaxLength),
            Ensure.NotNegative(sortOrder, nameof(sortOrder)),
            isActive,
            isListed);

        return Result.Success(category);
    }

    public void Update(string nameHe, string nameEn, string descriptionHe, string descriptionEn)
    {
        NameHe = Ensure.NotEmpty(nameHe, nameof(nameHe), NameMaxLength);
        NameEn = Ensure.NotEmpty(nameEn, nameof(nameEn), NameMaxLength);
        DescriptionHe = Ensure.Text(descriptionHe, nameof(descriptionHe), DescriptionMaxLength);
        DescriptionEn = Ensure.Text(descriptionEn, nameof(descriptionEn), DescriptionMaxLength);
    }

    public void SetCoverPhoto(Guid? photoId) => CoverPhotoId = photoId;

    public void SetActive(bool isActive) => IsActive = isActive;

    public void SetListed(bool isListed) => IsListed = isListed;

    public void SetSortOrder(int sortOrder) => SortOrder = Ensure.NotNegative(sortOrder, nameof(sortOrder));

    /// <summary>
    /// A category that still has published photos cannot be deleted; it can be deactivated instead.
    /// The caller supplies the count because the entity does not load its photos.
    /// </summary>
    public static Result EnsureCanBeDeleted(int publishedPhotoCount) =>
        Ensure.NotNegative(publishedPhotoCount, nameof(publishedPhotoCount)) > 0
            ? Result.Failure(CategoryErrors.HasPublishedPhotos)
            : Result.Success();
}
