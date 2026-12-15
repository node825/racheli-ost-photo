using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.SiteSettings;

namespace RacheliOstPhoto.Application.Photos.Commands;

/// <summary>
/// Racheli's explicit approval: publishes or hides one photo. Publishing needs an active category;
/// hiding also removes the photo from the home page hero.
/// </summary>
public sealed record SetPhotoPublishedCommand(Guid Id, bool IsPublished, Language Language) : IRequest<Result<PhotoDto>>;

internal sealed class SetPhotoPublishedValidator : AbstractValidator<SetPhotoPublishedCommand>
{
    public SetPhotoPublishedValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
    }
}

internal sealed class SetPhotoPublishedHandler(
    IPhotoRepository photos,
    ICategoryRepository categories,
    ISiteSettingsRepository siteSettings,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SetPhotoPublishedCommand, Result<PhotoDto>>
{
    public async Task<Result<PhotoDto>> Handle(SetPhotoPublishedCommand request, CancellationToken cancellationToken)
    {
        var photo = await photos.GetByIdAsync(request.Id, cancellationToken);
        if (photo is null)
        {
            return Result.Failure<PhotoDto>(PhotoErrors.NotFound);
        }

        if (request.IsPublished)
        {
            var category = await categories.GetByIdAsync(photo.CategoryId, cancellationToken);
            if (category is null)
            {
                return Result.Failure<PhotoDto>(CategoryErrors.NotFound);
            }

            var published = photo.Publish(category);
            if (published.IsFailure)
            {
                return Result.Failure<PhotoDto>(published.Error);
            }
        }
        else
        {
            photo.Unpublish();

            var settings = await siteSettings.GetAsync(cancellationToken);
            settings?.RemovePhoto(photo.Id);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(photo.ToDto(request.Language));
    }
}
