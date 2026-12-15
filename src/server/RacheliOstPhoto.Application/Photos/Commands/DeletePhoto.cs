using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.SiteSettings;

namespace RacheliOstPhoto.Application.Photos.Commands;

/// <summary>Removes the photo row and its three WebP variants. References from the hero and category cover are cleared first.</summary>
public sealed record DeletePhotoCommand(Guid Id) : IRequest<Result>;

internal sealed class DeletePhotoValidator : AbstractValidator<DeletePhotoCommand>
{
    public DeletePhotoValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
    }
}

internal sealed class DeletePhotoHandler(
    IPhotoRepository photos,
    ICategoryRepository categories,
    ISiteSettingsRepository siteSettings,
    IMediaStorage mediaStorage,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeletePhotoCommand, Result>
{
    public async Task<Result> Handle(DeletePhotoCommand request, CancellationToken cancellationToken)
    {
        var photo = await photos.GetByIdAsync(request.Id, cancellationToken);
        if (photo is null)
        {
            return Result.Failure(PhotoErrors.NotFound);
        }

        var settings = await siteSettings.GetAsync(cancellationToken);
        settings?.RemovePhoto(photo.Id);

        var category = await categories.GetByIdAsync(photo.CategoryId, cancellationToken);
        if (category?.CoverPhotoId == photo.Id)
        {
            category.SetCoverPhoto(null);
        }

        var storageKey = photo.StorageKey;
        photos.Remove(photo);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Files go last: if this fails the database is already consistent and an orphan file is harmless.
        await mediaStorage.DeleteAsync(storageKey, cancellationToken);

        return Result.Success();
    }
}
