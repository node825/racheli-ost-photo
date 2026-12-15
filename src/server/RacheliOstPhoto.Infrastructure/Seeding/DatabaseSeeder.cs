using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;
using RacheliOstPhoto.Domain.Packages;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.SiteSettings;
using RacheliOstPhoto.Domain.Testimonials;
using RacheliOstPhoto.Infrastructure.Options;
using RacheliOstPhoto.Infrastructure.Persistence;

namespace RacheliOstPhoto.Infrastructure.Seeding;

/// <summary>
/// Loads <c>seed/*.json</c> into an empty database. Runs only when <c>Seed:Enabled</c> is true (Development).
/// Every seeded photo is unpublished; Racheli publishes them one by one in the admin area.
/// </summary>
public sealed class DatabaseSeeder(
    AppDbContext context,
    IPasswordHasher passwordHasher,
    IOptions<SeedOptions> seedOptions,
    ILogger<DatabaseSeeder> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var options = seedOptions.Value;

        if (!options.Enabled)
        {
            logger.LogInformation("Seeding is disabled (Seed:Enabled = false)");
            return;
        }

        if (await context.Categories.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Database already contains data; seeding skipped");
            return;
        }

        var folder = Path.GetFullPath(options.Folder, Directory.GetCurrentDirectory());
        if (!Directory.Exists(folder))
        {
            throw new DirectoryNotFoundException($"Seed folder not found: {folder}. Set Seed:Folder or run from the Api project directory.");
        }

        logger.LogInformation("Seeding the database from {SeedFolder}", folder);

        var categories = await SeedCategoriesAsync(folder, cancellationToken);
        var photoCount = await SeedPhotosAsync(folder, categories, cancellationToken);
        var packageCount = await SeedPackagesAsync(folder, cancellationToken);
        var testimonialCount = await SeedTestimonialsAsync(folder, cancellationToken);
        var faqCount = await SeedFaqAsync(folder, cancellationToken);
        await SeedSiteSettingsAsync(folder, cancellationToken);
        await SeedAdminUserAsync(options, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seeded {Categories} categories, {Photos} photos (all unpublished), {Packages} packages, {Testimonials} testimonials, {FaqItems} FAQ items, site settings and the admin user {AdminEmail}",
            categories.Count,
            photoCount,
            packageCount,
            testimonialCount,
            faqCount,
            options.AdminEmail);
    }

    private async Task<Dictionary<string, Category>> SeedCategoriesAsync(string folder, CancellationToken cancellationToken)
    {
        var seeds = await ReadAsync<List<CategorySeed>>(folder, "categories.json", cancellationToken);
        var categories = new Dictionary<string, Category>(StringComparer.Ordinal);

        foreach (var seed in seeds)
        {
            var category = Unwrap(
                Category.Create(seed.Slug, seed.NameHe, seed.NameEn, seed.DescriptionHe, seed.DescriptionEn, seed.SortOrder, seed.IsActive, seed.IsListed),
                $"category '{seed.Slug}'");

            categories.Add(category.Slug, category);
            context.Categories.Add(category);
        }

        return categories;
    }

    private async Task<int> SeedPhotosAsync(string folder, Dictionary<string, Category> categories, CancellationToken cancellationToken)
    {
        var seeds = await ReadAsync<List<PhotoSeed>>(folder, "photos.json", cancellationToken);

        foreach (var seed in seeds)
        {
            if (!categories.TryGetValue(seed.CategorySlug, out var category))
            {
                throw new InvalidOperationException($"photos.json refers to unknown category '{seed.CategorySlug}'.");
            }

            var photo = Photo.Create(
                seed.StorageKey,
                seed.OriginalFileName,
                seed.Width,
                seed.Height,
                seed.SizeBytes,
                seed.AltHe,
                seed.AltEn,
                category.Id,
                seed.SortOrder,
                seed.TakenAt,
                seed.DominantColorHex);

            photo.SetFeatured(seed.IsFeatured);
            context.Photos.Add(photo);
        }

        return seeds.Count;
    }

    private async Task<int> SeedPackagesAsync(string folder, CancellationToken cancellationToken)
    {
        var seeds = await ReadAsync<List<PackageSeed>>(folder, "packages.json", cancellationToken);

        foreach (var seed in seeds)
        {
            var package = Unwrap(
                Package.Create(
                    seed.Slug,
                    seed.NameHe,
                    seed.NameEn,
                    seed.DescriptionHe,
                    seed.DescriptionEn,
                    seed.PriceIls,
                    seed.DurationMinutes,
                    seed.IncludedPhotos,
                    seed.SortOrder,
                    seed.IsHighlighted,
                    seed.IsSample),
                $"package '{seed.Slug}'");

            package.ReplaceFeatures(seed.Features.Select(feature => new PackageFeatureText(feature.TextHe, feature.TextEn)));
            context.Packages.Add(package);
        }

        return seeds.Count;
    }

    private async Task<int> SeedTestimonialsAsync(string folder, CancellationToken cancellationToken)
    {
        var seeds = await ReadAsync<List<TestimonialSeed>>(folder, "testimonials.json", cancellationToken);

        foreach (var seed in seeds)
        {
            context.Testimonials.Add(Testimonial.Create(seed.AuthorName, seed.TextHe, seed.TextEn, photoId: null, seed.SortOrder, seed.IsPublished));
        }

        return seeds.Count;
    }

    private async Task<int> SeedFaqAsync(string folder, CancellationToken cancellationToken)
    {
        var seeds = await ReadAsync<List<FaqSeed>>(folder, "faq.json", cancellationToken);

        foreach (var seed in seeds)
        {
            context.FaqItems.Add(FaqItem.Create(seed.Section, seed.QuestionHe, seed.QuestionEn, seed.AnswerHe, seed.AnswerEn, seed.SortOrder, seed.IsActive));
        }

        return seeds.Count;
    }

    private async Task SeedSiteSettingsAsync(string folder, CancellationToken cancellationToken)
    {
        var seed = await ReadAsync<SiteSettingsSeed>(folder, "site-settings.json", cancellationToken);

        var content = new SiteSettingsContent(
            seed.PhotographerNameHe,
            seed.PhotographerNameEn,
            seed.TaglineHe,
            seed.TaglineEn,
            seed.AboutHe,
            seed.AboutEn,
            seed.Phone,
            seed.WhatsAppNumber,
            seed.Email,
            seed.Instagram,
            seed.ServiceAreaHe,
            seed.ServiceAreaEn);

        context.SiteSettings.Add(SiteSettings.Create(content));
    }

    private async Task SeedAdminUserAsync(SeedOptions options, CancellationToken cancellationToken)
    {
        if (await context.AdminUsers.AnyAsync(cancellationToken))
        {
            return;
        }

        // The password itself is never logged; only the email is.
        var passwordHash = passwordHasher.Hash(options.AdminPassword!);
        context.AdminUsers.Add(AdminUser.Create(options.AdminEmail, passwordHash));
    }

    private static TValue Unwrap<TValue>(Result<TValue> result, string what) =>
        result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException($"Seed data for {what} is invalid: {result.Error.Code} ({result.Error.Message})");

    private static async Task<TValue> ReadAsync<TValue>(string folder, string fileName, CancellationToken cancellationToken)
    {
        var path = Path.Combine(folder, fileName);
        await using var stream = File.OpenRead(path);

        return await JsonSerializer.DeserializeAsync<TValue>(stream, JsonOptions, cancellationToken)
               ?? throw new InvalidOperationException($"Seed file {fileName} is empty.");
    }
}
