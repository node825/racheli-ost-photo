using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Photos.Commands;

/// <summary>Edits alt texts, category, capture date and the featured flag of one photo.</summary>
public sealed record UpdatePhotoCommand(
    Guid Id,
    string AltHe,
    string AltEn,
    Guid CategoryId,
    DateOnly? TakenAt,
    bool IsFeatured,
    Language Language) : IRequest<Result<PhotoDto>>;

internal sealed class UpdatePhotoValidator : AbstractValidator<UpdatePhotoCommand>
{
    public UpdatePhotoValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
        RuleFor(command => command.CategoryId).NotEmpty().WithErrorCode("validation.required");
        RuleFor(command => command.AltHe).MaximumLength(Photo.AltMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.AltEn).MaximumLength(Photo.AltMaxLength).WithErrorCode("validation.too_long");
    }
}

internal sealed class UpdatePhotoHandler(IPhotoRepository photos, ICategoryRepository categories, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdatePhotoCommand, Result<PhotoDto>>
{
    public async Task<Result<PhotoDto>> Handle(UpdatePhotoCommand request, CancellationToken cancellationToken)
    {
        var photo = await photos.GetByIdAsync(request.Id, cancellationToken);
        if (photo is null)
        {
            return Result.Failure<PhotoDto>(PhotoErrors.NotFound);
        }

        var category = await categories.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result.Failure<PhotoDto>(CategoryErrors.NotFound);
        }

        var updated = photo.UpdateDetails(request.AltHe, request.AltEn, category, request.TakenAt);
        if (updated.IsFailure)
        {
            return Result.Failure<PhotoDto>(updated.Error);
        }

        photo.SetFeatured(request.IsFeatured);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(photo.ToDto(request.Language));
    }
}
