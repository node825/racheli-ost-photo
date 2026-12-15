using FluentValidation;
using RacheliOstPhoto.Application.Categories.Queries;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Categories.Commands;

/// <summary>Edits texts, listing and cover photo. The slug is immutable, so it is not here.</summary>
public sealed record UpdateCategoryCommand(
    Guid Id,
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    bool IsListed,
    Guid? CoverPhotoId,
    Language Language) : IRequest<Result<CategoryDto>>;

internal sealed class UpdateCategoryValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
        RuleFor(command => command.NameHe).NotEmpty().WithErrorCode("validation.required").MaximumLength(Category.NameMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.NameEn).NotEmpty().WithErrorCode("validation.required").MaximumLength(Category.NameMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.DescriptionHe).MaximumLength(Category.DescriptionMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.DescriptionEn).MaximumLength(Category.DescriptionMaxLength).WithErrorCode("validation.too_long");
    }
}

internal sealed class UpdateCategoryHandler(
    ICategoryRepository categories,
    IPhotoRepository photos,
    IAppDbContext db,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateCategoryCommand, Result<CategoryDto>>
{
    public async Task<Result<CategoryDto>> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(request.Id, cancellationToken);
        if (category is null)
        {
            return Result.Failure<CategoryDto>(CategoryErrors.NotFound);
        }

        if (request.CoverPhotoId is { } coverPhotoId)
        {
            var cover = await photos.GetByIdAsync(coverPhotoId, cancellationToken);
            if (cover is null || cover.CategoryId != category.Id)
            {
                return Result.Failure<CategoryDto>(CategoryErrors.CoverPhotoInvalid);
            }
        }

        category.Update(request.NameHe, request.NameEn, request.DescriptionHe, request.DescriptionEn);
        category.SetListed(request.IsListed);
        category.SetCoverPhoto(request.CoverPhotoId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dtos = await CategoryProjection.ToDtosAsync(db, [category], request.Language, cancellationToken);
        return Result.Success(dtos[0]);
    }
}
