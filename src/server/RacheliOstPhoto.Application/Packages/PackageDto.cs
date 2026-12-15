using RacheliOstPhoto.Application.Common.Localization;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Application.Packages;

public sealed record PackageFeatureDto(Guid Id, string Text, string TextHe, string TextEn, int SortOrder);

public sealed record PackageDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    decimal PriceIls,
    int DurationMinutes,
    int IncludedPhotos,
    int SortOrder,
    bool IsActive,
    bool IsHighlighted,
    bool IsSample,
    IReadOnlyList<PackageFeatureDto> Features);

internal static class PackageMappings
{
    public static PackageDto ToDto(this Package package, Language language) =>
        new(
            package.Id,
            package.Slug,
            language.Pick(package.NameHe, package.NameEn),
            language.Pick(package.DescriptionHe, package.DescriptionEn),
            package.NameHe,
            package.NameEn,
            package.DescriptionHe,
            package.DescriptionEn,
            package.PriceIls,
            package.DurationMinutes,
            package.IncludedPhotos,
            package.SortOrder,
            package.IsActive,
            package.IsHighlighted,
            package.IsSample,
            package.Features
                .OrderBy(feature => feature.SortOrder)
                .Select(feature => new PackageFeatureDto(
                    feature.Id,
                    language.Pick(feature.TextHe, feature.TextEn),
                    feature.TextHe,
                    feature.TextEn,
                    feature.SortOrder))
                .ToList());
}
