using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Categories.Commands;

/// <summary>
/// Deletes an empty category. Published photos block deletion by the domain rule; unpublished ones block it too,
/// because the foreign key would otherwise orphan them. Deactivating is always available instead.
/// </summary>
public sealed record DeleteCategoryCommand(Guid Id) : IRequest<Result>;

internal sealed class DeleteCategoryValidator : AbstractValidator<DeleteCategoryCommand>
{
    public DeleteCategoryValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
    }
}

internal sealed class DeleteCategoryHandler(ICategoryRepository categories, IPhotoRepository photos, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteCategoryCommand, Result>
{
    public async Task<Result> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(request.Id, cancellationToken);
        if (category is null)
        {
            return Result.Failure(CategoryErrors.NotFound);
        }

        var publishedCount = await photos.CountPublishedInCategoryAsync(category.Id, cancellationToken);
        var deletable = Category.EnsureCanBeDeleted(publishedCount);
        if (deletable.IsFailure)
        {
            return deletable;
        }

        if (await photos.CountInCategoryAsync(category.Id, cancellationToken) > 0)
        {
            return Result.Failure(CategoryErrors.HasPhotos);
        }

        categories.Remove(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
