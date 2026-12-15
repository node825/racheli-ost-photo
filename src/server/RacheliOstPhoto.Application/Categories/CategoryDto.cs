using RacheliOstPhoto.Application.Common.Localization;
using RacheliOstPhoto.Application.Photos;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Categories;

/// <summary>A category with its resolved texts, the raw pairs for admin, its cover photo and photo counts.</summary>
public sealed record CategoryDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    PhotoDto? CoverPhoto,
    int PublishedPhotoCount,
    int TotalPhotoCount,
    int SortOrder,
    bool IsActive,
    bool IsListed);

internal static class CategoryMappings
{
    public static CategoryDto ToDto(
        this Category category,
        Language language,
        PhotoDto? coverPhoto,
        int publishedPhotoCount,
        int totalPhotoCount) =>
        new(
            category.Id,
            category.Slug,
            language.Pick(category.NameHe, category.NameEn),
            language.Pick(category.DescriptionHe, category.DescriptionEn),
            category.NameHe,
            category.NameEn,
            category.DescriptionHe,
            category.DescriptionEn,
            coverPhoto,
            publishedPhotoCount,
            totalPhotoCount,
            category.SortOrder,
            category.IsActive,
            category.IsListed);
}
