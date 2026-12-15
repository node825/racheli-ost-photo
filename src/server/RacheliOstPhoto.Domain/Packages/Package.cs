using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Packages;

/// <summary>
/// A photo session offer with a price in ILS and a list of included features. Three are seeded; the Outdoor one
/// is real, the other two are samples flagged <see cref="IsSample"/>.
/// </summary>
public sealed class Package : Entity
{
    public const int NameMaxLength = 80;
    public const int DescriptionMaxLength = 600;
    public const int MinDurationMinutes = 15;

    private readonly List<PackageFeature> _features = [];

    private Package()
    {
        // EF Core materialisation.
    }

    private Package(
        string slug,
        string nameHe,
        string nameEn,
        string descriptionHe,
        string descriptionEn,
        decimal priceIls,
        int durationMinutes,
        int includedPhotos,
        int sortOrder,
        bool isHighlighted,
        bool isSample)
    {
        Slug = slug;
        NameHe = nameHe;
        NameEn = nameEn;
        DescriptionHe = descriptionHe;
        DescriptionEn = descriptionEn;
        PriceIls = priceIls;
        DurationMinutes = durationMinutes;
        IncludedPhotos = includedPhotos;
        SortOrder = sortOrder;
        IsHighlighted = isHighlighted;
        IsSample = isSample;
        IsActive = true;
    }

    /// <summary>Immutable after creation.</summary>
    public string Slug { get; private set; } = string.Empty;

    public string NameHe { get; private set; } = string.Empty;

    public string NameEn { get; private set; } = string.Empty;

    public string DescriptionHe { get; private set; } = string.Empty;

    public string DescriptionEn { get; private set; } = string.Empty;

    public decimal PriceIls { get; private set; }

    public int DurationMinutes { get; private set; }

    public int IncludedPhotos { get; private set; }

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>The visually emphasised card in the middle of the packages page.</summary>
    public bool IsHighlighted { get; private set; }

    /// <summary>Seeded sample offer, not a real one; shown with a sample marker in admin.</summary>
    public bool IsSample { get; private set; }

    public IReadOnlyList<PackageFeature> Features => _features.AsReadOnly();

    public static Result<Package> Create(
        string slug,
        string nameHe,
        string nameEn,
        string descriptionHe,
        string descriptionEn,
        decimal priceIls,
        int durationMinutes,
        int includedPhotos,
        int sortOrder,
        bool isHighlighted = false,
        bool isSample = false)
    {
        if (!Slugs.IsValid(slug))
        {
            return Result.Failure<Package>(PackageErrors.InvalidSlug);
        }

        var rules = CheckNumbers(priceIls, durationMinutes, includedPhotos);
        if (rules.IsFailure)
        {
            return Result.Failure<Package>(rules.Error);
        }

        var package = new Package(
            slug,
            Ensure.NotEmpty(nameHe, nameof(nameHe), NameMaxLength),
            Ensure.NotEmpty(nameEn, nameof(nameEn), NameMaxLength),
            Ensure.Text(descriptionHe, nameof(descriptionHe), DescriptionMaxLength),
            Ensure.Text(descriptionEn, nameof(descriptionEn), DescriptionMaxLength),
            priceIls,
            durationMinutes,
            includedPhotos,
            Ensure.NotNegative(sortOrder, nameof(sortOrder)),
            isHighlighted,
            isSample);

        return Result.Success(package);
    }

    public Result Update(
        string nameHe,
        string nameEn,
        string descriptionHe,
        string descriptionEn,
        decimal priceIls,
        int durationMinutes,
        int includedPhotos,
        bool isHighlighted)
    {
        var rules = CheckNumbers(priceIls, durationMinutes, includedPhotos);
        if (rules.IsFailure)
        {
            return rules;
        }

        NameHe = Ensure.NotEmpty(nameHe, nameof(nameHe), NameMaxLength);
        NameEn = Ensure.NotEmpty(nameEn, nameof(nameEn), NameMaxLength);
        DescriptionHe = Ensure.Text(descriptionHe, nameof(descriptionHe), DescriptionMaxLength);
        DescriptionEn = Ensure.Text(descriptionEn, nameof(descriptionEn), DescriptionMaxLength);
        PriceIls = priceIls;
        DurationMinutes = durationMinutes;
        IncludedPhotos = includedPhotos;
        IsHighlighted = isHighlighted;
        return Result.Success();
    }

    /// <summary>Replaces the feature list in the given order.</summary>
    public void ReplaceFeatures(IEnumerable<PackageFeatureText> features)
    {
        ArgumentNullException.ThrowIfNull(features);

        _features.Clear();
        var sortOrder = 0;
        foreach (var feature in features)
        {
            _features.Add(new PackageFeature(Id, feature.TextHe, feature.TextEn, sortOrder));
            sortOrder++;
        }
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public void SetSortOrder(int sortOrder) => SortOrder = Ensure.NotNegative(sortOrder, nameof(sortOrder));

    private static Result CheckNumbers(decimal priceIls, int durationMinutes, int includedPhotos)
    {
        if (priceIls <= 0)
        {
            return Result.Failure(PackageErrors.PriceNotPositive);
        }

        if (includedPhotos < 1)
        {
            return Result.Failure(PackageErrors.IncludedPhotosTooFew);
        }

        if (durationMinutes < MinDurationMinutes)
        {
            return Result.Failure(PackageErrors.DurationTooShort);
        }

        return Result.Success();
    }
}
