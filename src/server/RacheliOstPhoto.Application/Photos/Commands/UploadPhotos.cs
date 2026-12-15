using System.Globalization;
using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Media;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Photos.Commands;

/// <summary>
/// Adds up to ten photos to a category. Each file is checked by its leading bytes, decoded once, stored as three
/// WebP variants and recorded as an unpublished <see cref="Photo"/>. The original bytes are never written anywhere.
/// </summary>
public sealed record UploadPhotosCommand(Guid CategoryId, IReadOnlyList<UploadedFile> Files, Language Language)
    : IRequest<Result<IReadOnlyList<PhotoDto>>>;

internal sealed class UploadPhotosValidator : AbstractValidator<UploadPhotosCommand>
{
    public UploadPhotosValidator()
    {
        RuleFor(command => command.CategoryId).NotEmpty().WithErrorCode("validation.required");

        RuleFor(command => command.Files)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode("validation.required")
            .Must(files => files.Count >= 1 && files.Count <= ImageSignatures.MaxFilesPerUpload)
            .WithErrorCode("photo.files.count_invalid");

        // Field names come out as files[2].contentType, so the client can mark the exact file.
        RuleForEach(command => command.Files).ChildRules(file =>
        {
            file.RuleFor(f => f.FileName)
                .NotEmpty().WithErrorCode("validation.required")
                .MaximumLength(Photo.FileNameMaxLength).WithErrorCode("validation.too_long");

            file.RuleFor(f => f.ContentType)
                .Must(ImageSignatures.IsAllowedContentType).WithErrorCode("photo.file.unsupported_type");

            file.RuleFor(f => f.Length)
                .GreaterThan(0).WithErrorCode("photo.file.empty")
                .LessThanOrEqualTo(ImageSignatures.MaxFileSizeBytes).WithErrorCode("photo.file.too_large");
        });
    }
}

internal sealed class UploadPhotosHandler(
    ICategoryRepository categories,
    IPhotoRepository photos,
    IImageProcessor imageProcessor,
    IMediaStorage mediaStorage,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UploadPhotosCommand, Result<IReadOnlyList<PhotoDto>>>
{
    public async Task<Result<IReadOnlyList<PhotoDto>>> Handle(UploadPhotosCommand request, CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result.Failure<IReadOnlyList<PhotoDto>>(CategoryErrors.NotFound);
        }

        // Cheap check over the whole batch first: twelve bytes per file reject a renamed executable or a
        // mislabelled file before any image is decoded or written.
        var mismatched = await FindSignatureMismatchesAsync(request.Files, cancellationToken);
        if (mismatched.Count > 0)
        {
            return InvalidImages(mismatched);
        }

        var nextSortOrder = await photos.GetNextSortOrderAsync(category.Id, cancellationToken);
        var created = new List<Photo>(request.Files.Count);
        var storedKeys = new List<Guid>(request.Files.Count);

        try
        {
            for (var index = 0; index < request.Files.Count; index++)
            {
                var photo = await ProcessAndStoreAsync(request.Files[index], category, nextSortOrder + index, storedKeys, cancellationToken);
                if (photo is null)
                {
                    // The signature was right but the decoder still rejected the file (truncated or corrupt).
                    await RemoveStoredAsync(storedKeys);
                    return InvalidImages([index]);
                }

                photos.Add(photo);
                created.Add(photo);
            }

            // One save for the whole batch: either every photo row exists or none does.
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // An infrastructure fault (disk full, database down) midway: remove the variants this batch already
            // wrote so no orphan files remain, then let the global handler turn the exception into a 500.
            await RemoveStoredAsync(storedKeys);
            throw;
        }

        return Result.Success<IReadOnlyList<PhotoDto>>(created.Select(photo => photo.ToDto(request.Language)).ToList());
    }

    /// <summary>Indexes of the files whose leading bytes are not a supported image or disagree with the declared content type.</summary>
    private static async Task<List<int>> FindSignatureMismatchesAsync(IReadOnlyList<UploadedFile> files, CancellationToken cancellationToken)
    {
        var mismatched = new List<int>();
        var header = new byte[ImageSignatures.HeaderLength];

        for (var index = 0; index < files.Count; index++)
        {
            await using var stream = files[index].OpenRead();
            var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);

            if (!ImageSignatures.Matches(header.AsSpan(0, read), files[index].ContentType))
            {
                mismatched.Add(index);
            }
        }

        return mismatched;
    }

    /// <summary>
    /// Decodes one file into its three variants, writes them under a fresh storage key and builds the photo row.
    /// Returns null when the bytes are not a decodable image. The key is added to <paramref name="storedKeys"/>
    /// before the first write, so a failure midway can clean up whatever landed on disk.
    /// </summary>
    private async Task<Photo?> ProcessAndStoreAsync(
        UploadedFile file,
        Category category,
        int sortOrder,
        List<Guid> storedKeys,
        CancellationToken cancellationToken)
    {
        ProcessedImage processed;

        await using (var source = file.OpenRead())
        {
            try
            {
                processed = await imageProcessor.ProcessAsync(source, cancellationToken);
            }
            catch (InvalidImageException)
            {
                return null;
            }
        }

        var storageKey = Guid.CreateVersion7();
        storedKeys.Add(storageKey);

        try
        {
            foreach (var variant in processed.Variants)
            {
                await mediaStorage.SaveAsync(variant.Variant, storageKey, variant.Content, cancellationToken);
            }
        }
        finally
        {
            foreach (var variant in processed.Variants)
            {
                await variant.Content.DisposeAsync();
            }
        }

        // Alt text starts as the category name in both languages; the admin refines it in the editor.
        // The original file name is kept only when it cannot identify a child (see OriginalFileNamePolicy).
        return Photo.Create(
            storageKey,
            OriginalFileNamePolicy.Keep(file.FileName),
            processed.Width,
            processed.Height,
            processed.SizeBytes,
            category.NameHe,
            category.NameEn,
            category.Id,
            sortOrder,
            takenAt: null,
            processed.DominantColorHex);
    }

    private async Task RemoveStoredAsync(IReadOnlyList<Guid> storageKeys)
    {
        // Compensation must run even when the request itself was cancelled, so no token is passed along.
        foreach (var storageKey in storageKeys)
        {
            await mediaStorage.DeleteAsync(storageKey, CancellationToken.None);
        }
    }

    /// <summary>A validation failure naming each rejected file as <c>files[i]</c>, the way the client addresses them.</summary>
    private static Result<IReadOnlyList<PhotoDto>> InvalidImages(IReadOnlyList<int> indexes)
    {
        var fieldErrors = indexes.ToDictionary(
            index => string.Create(CultureInfo.InvariantCulture, $"files[{index}]"),
            _ => new[] { PhotoErrors.InvalidImage.Code },
            StringComparer.Ordinal);

        return Result.Failure<IReadOnlyList<PhotoDto>>(new ValidationError(fieldErrors));
    }
}
