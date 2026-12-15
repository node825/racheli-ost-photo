using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Infrastructure.Seeding;

// Shapes of the files in seed/*.json. Property names are camelCase in the files; System.Text.Json maps them.

internal sealed record CategorySeed(
    string Slug,
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    int SortOrder,
    bool IsActive = true,
    bool IsListed = true);

internal sealed record PackageFeatureSeed(string TextHe, string TextEn);

internal sealed record PackageSeed(
    string Slug,
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    decimal PriceIls,
    int DurationMinutes,
    int IncludedPhotos,
    int SortOrder,
    bool IsHighlighted,
    bool IsSample,
    IReadOnlyList<PackageFeatureSeed> Features);

internal sealed record TestimonialSeed(
    string AuthorName,
    string TextHe,
    string TextEn,
    int SortOrder,
    bool IsPublished);

internal sealed record FaqSeed(
    FaqSection Section,
    string QuestionHe,
    string QuestionEn,
    string AnswerHe,
    string AnswerEn,
    int SortOrder,
    bool IsActive = true);

internal sealed record SiteSettingsSeed(
    string PhotographerNameHe,
    string PhotographerNameEn,
    string TaglineHe,
    string TaglineEn,
    string AboutHe,
    string AboutEn,
    string Phone,
    string WhatsAppNumber,
    string Email,
    string Instagram,
    string ServiceAreaHe,
    string ServiceAreaEn);

internal sealed record PhotoSeed(
    Guid StorageKey,
    string CategorySlug,
    string? OriginalFileName,
    int Width,
    int Height,
    long SizeBytes,
    string AltHe,
    string AltEn,
    int SortOrder,
    bool IsFeatured,
    DateOnly? TakenAt,
    string DominantColorHex);
