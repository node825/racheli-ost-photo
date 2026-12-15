using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Photos;

/// <summary>
/// A processed photo: three WebP variants on disk under <see cref="StorageKey"/>, never the original.
/// Every photo starts unpublished; only an explicit <see cref="Publish"/> by the admin makes it visible.
/// </summary>
public sealed class Photo : Entity
{
    public const int AltMaxLength = 200;
    public const int FileNameMaxLength = 260;

    private Photo()
    {
        // EF Core materialisation.
    }

    private Photo(
        Guid storageKey,
        string? originalFileName,
        int width,
        int height,
        long sizeBytes,
        string altHe,
        string altEn,
        Guid categoryId,
        int sortOrder,
        DateOnly? takenAt,
        string dominantColorHex)
    {
        StorageKey = storageKey;
        OriginalFileName = originalFileName;
        Width = width;
        Height = height;
        SizeBytes = sizeBytes;
        AltHe = altHe;
        AltEn = altEn;
        CategoryId = categoryId;
        SortOrder = sortOrder;
        TakenAt = takenAt;
        DominantColorHex = dominantColorHex;
        IsPublished = false;
        IsFeatured = false;
    }

    /// <summary>File name stem of the three variants: <c>media/{variant}/{StorageKey}.webp</c>.</summary>
    public Guid StorageKey { get; private set; }

    /// <summary>Kept only for numbered portfolio files; null when the original name could identify a child.</summary>
    public string? OriginalFileName { get; private set; }

    /// <summary>Pixel width of the largest variant.</summary>
    public int Width { get; private set; }

    /// <summary>Pixel height of the largest variant.</summary>
    public int Height { get; private set; }

    public long SizeBytes { get; private set; }

    public string AltHe { get; private set; } = string.Empty;

    public string AltEn { get; private set; } = string.Empty;

    public Guid CategoryId { get; private set; }

    public int SortOrder { get; private set; }

    public bool IsPublished { get; private set; }

    /// <summary>Featured photos feed the home page hero. Only published ones are served.</summary>
    public bool IsFeatured { get; private set; }

    public DateOnly? TakenAt { get; private set; }

    /// <summary>Average colour in <c>#RRGGBB</c> form, used as the placeholder behind the loading image.</summary>
    public string DominantColorHex { get; private set; } = "#EEE3E0";

    public static Photo Create(
        Guid storageKey,
        string? originalFileName,
        int width,
        int height,
        long sizeBytes,
        string altHe,
        string altEn,
        Guid categoryId,
        int sortOrder,
        DateOnly? takenAt,
        string dominantColorHex) =>
        new(
            Ensure.NotEmpty(storageKey, nameof(storageKey)),
            Ensure.OptionalText(originalFileName, nameof(originalFileName), FileNameMaxLength),
            Ensure.Positive(width, nameof(width)),
            Ensure.Positive(height, nameof(height)),
            Ensure.Positive(sizeBytes, nameof(sizeBytes)),
            Ensure.Text(altHe, nameof(altHe), AltMaxLength),
            Ensure.Text(altEn, nameof(altEn), AltMaxLength),
            Ensure.NotEmpty(categoryId, nameof(categoryId)),
            Ensure.NotNegative(sortOrder, nameof(sortOrder)),
            takenAt,
            Ensure.ColorHex(dominantColorHex, nameof(dominantColorHex)));

    /// <summary>A photo cannot be published while its category is inactive.</summary>
    public Result Publish(Category category)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (category.Id != CategoryId)
        {
            throw new DomainException("The category passed to Publish is not the photo's category.");
        }

        if (!category.IsActive)
        {
            return Result.Failure(PhotoErrors.CategoryInactive);
        }

        IsPublished = true;
        return Result.Success();
    }

    public void Unpublish() => IsPublished = false;

    public void SetFeatured(bool isFeatured) => IsFeatured = isFeatured;

    /// <summary>Edits alt texts, category and capture date. A published photo cannot move to an inactive category.</summary>
    public Result UpdateDetails(string altHe, string altEn, Category category, DateOnly? takenAt)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (IsPublished && !category.IsActive)
        {
            return Result.Failure(PhotoErrors.CategoryInactive);
        }

        AltHe = Ensure.Text(altHe, nameof(altHe), AltMaxLength);
        AltEn = Ensure.Text(altEn, nameof(altEn), AltMaxLength);
        CategoryId = category.Id;
        TakenAt = takenAt;
        return Result.Success();
    }

    public void SetSortOrder(int sortOrder) => SortOrder = Ensure.NotNegative(sortOrder, nameof(sortOrder));
}
