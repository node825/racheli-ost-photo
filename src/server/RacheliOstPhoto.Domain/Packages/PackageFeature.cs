using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Packages;

/// <summary>One bullet in a package's feature list, in both languages. Owned by its <see cref="Package"/>.</summary>
public sealed class PackageFeature : Entity
{
    public const int TextMaxLength = 160;

    private PackageFeature()
    {
        // EF Core materialisation.
    }

    internal PackageFeature(Guid packageId, string textHe, string textEn, int sortOrder)
    {
        PackageId = Ensure.NotEmpty(packageId, nameof(packageId));
        TextHe = Ensure.NotEmpty(textHe, nameof(textHe), TextMaxLength);
        TextEn = Ensure.NotEmpty(textEn, nameof(textEn), TextMaxLength);
        SortOrder = Ensure.NotNegative(sortOrder, nameof(sortOrder));
    }

    public Guid PackageId { get; private set; }

    public string TextHe { get; private set; } = string.Empty;

    public string TextEn { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }
}

/// <summary>Input for <see cref="Package.ReplaceFeatures"/>: one feature text in both languages.</summary>
public readonly record struct PackageFeatureText(string TextHe, string TextEn);
