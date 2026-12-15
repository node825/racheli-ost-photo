using System.Diagnostics;
using Microsoft.Extensions.Logging;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Media;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.MediaImport;

/// <summary>
/// Runs an <see cref="ImportPlan"/>: decodes each original once, writes its three WebP variants under a fresh
/// storage key and records an unpublished <see cref="Photo"/>. The flow per file mirrors the admin upload command,
/// so imported and uploaded photos are indistinguishable. Unlike upload, which is one transaction per batch, the
/// import saves after every file: a corrupt original in the middle of a hundred must not throw the rest away, and
/// a rerun after fixing it only has to import what is still missing.
/// </summary>
public sealed class ImportService(
    ICategoryRepository categories,
    IPhotoRepository photos,
    IImageProcessor imageProcessor,
    IMediaStorage mediaStorage,
    IUnitOfWork unitOfWork,
    ILogger<ImportService> logger)
{
    public async Task<ImportReport> RunAsync(ImportPlan plan, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var stopwatch = Stopwatch.StartNew();
        var imported = new List<ImportedFile>(plan.Files.Count);
        var skipped = new List<SkippedFile>(plan.Skipped);
        var categoriesBySlug = new Dictionary<string, Category?>(StringComparer.Ordinal);

        foreach (var file in plan.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!categoriesBySlug.TryGetValue(file.Slug, out var category))
            {
                category = await categories.GetBySlugAsync(file.Slug, cancellationToken);
                categoriesBySlug[file.Slug] = category;
            }

            if (category is null)
            {
                skipped.Add(new SkippedFile(file.FileName, $"no category with slug '{file.Slug}' exists; check the mapping file"));
                continue;
            }

            var outcome = await ImportOneAsync(file, category, cancellationToken);

            if (outcome.Imported is not null)
            {
                imported.Add(outcome.Imported);
                logger.LogInformation("Imported {FileName} into {Slug} as {StorageKey}", file.FileName, file.Slug, outcome.Imported.StorageKey);
            }
            else
            {
                skipped.Add(new SkippedFile(file.FileName, outcome.Reason!));
                logger.LogWarning("Skipped {FileName}: {Reason}", file.FileName, outcome.Reason);
            }
        }

        stopwatch.Stop();
        return new ImportReport(plan.SourceFolder, imported, skipped, plan.IgnoredCount, stopwatch.Elapsed);
    }

    /// <summary>
    /// One file, start to finish. The storage key is chosen before the first write, so whatever landed on disk can be
    /// removed when the database save fails; a photo row without files or files without a row must never remain.
    /// </summary>
    private async Task<Outcome> ImportOneAsync(PlannedFile file, Category category, CancellationToken cancellationToken)
    {
        ProcessedImage processed;

        try
        {
            await using var source = File.OpenRead(file.Path);
            processed = await imageProcessor.ProcessAsync(source, cancellationToken);
        }
        catch (InvalidImageException exception)
        {
            return Outcome.Skip($"cannot be decoded as an image ({exception.Message})");
        }
        catch (IOException exception)
        {
            return Outcome.Skip($"cannot be read ({exception.Message})");
        }

        var storageKey = Guid.CreateVersion7();
        Photo? photo = null;

        try
        {
            long bytesWritten = 0;

            foreach (var variant in processed.Variants)
            {
                bytesWritten += variant.Content.Length;
                await mediaStorage.SaveAsync(variant.Variant, storageKey, variant.Content, cancellationToken);
            }

            var sortOrder = file.SortOrder ?? await photos.GetNextSortOrderAsync(category.Id, cancellationToken);

            // Alt text starts as the category name in both languages, as with upload; the admin refines it later.
            photo = Photo.Create(
                storageKey,
                file.KeptFileName,
                processed.Width,
                processed.Height,
                processed.SizeBytes,
                category.NameHe,
                category.NameEn,
                category.Id,
                sortOrder,
                takenAt: null,
                processed.DominantColorHex);

            photos.Add(photo);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Outcome.Done(new ImportedFile(file.FileName, category.Slug, storageKey, sortOrder, bytesWritten));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Compensation runs without the token: a cancelled run must still leave no orphan variants behind.
            await mediaStorage.DeleteAsync(storageKey, CancellationToken.None);

            if (photo is not null)
            {
                // Forget the failed row, or the next file's save would retry it and fail for the same reason.
                photos.Remove(photo);
            }

            logger.LogError(exception, "Importing {FileName} failed", file.FileName);
            return Outcome.Skip($"failed after processing ({exception.Message})");
        }
        catch (OperationCanceledException)
        {
            await mediaStorage.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }
        finally
        {
            foreach (var variant in processed.Variants)
            {
                await variant.Content.DisposeAsync();
            }
        }
    }

    private sealed record Outcome(ImportedFile? Imported, string? Reason)
    {
        public static Outcome Done(ImportedFile imported) => new(imported, null);

        public static Outcome Skip(string reason) => new(null, reason);
    }
}
