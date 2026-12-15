using FluentValidation;
using RacheliOstPhoto.Application.Categories.Queries;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Categories.Commands;

public sealed record CreateCategoryCommand(
    string Slug,
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    bool IsActive,
    bool IsListed,
    Language Language) : IRequest<Result<CategoryDto>>;

internal sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator()
    {
        RuleFor(command => command.Slug).Must(Slugs.IsValid).WithErrorCode("category.slug.invalid");
        RuleFor(command => command.NameHe).NotEmpty().WithErrorCode("validation.required").MaximumLength(Category.NameMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.NameEn).NotEmpty().WithErrorCode("validation.required").MaximumLength(Category.NameMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.DescriptionHe).MaximumLength(Category.DescriptionMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.DescriptionEn).MaximumLength(Category.DescriptionMaxLength).WithErrorCode("validation.too_long");
    }
}

internal sealed class CreateCategoryHandler(ICategoryRepository categories, IAppDbContext db, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCategoryCommand, Result<CategoryDto>>
{
    public async Task<Result<CategoryDto>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        if (await categories.SlugExistsAsync(request.Slug, cancellationToken))
        {
            return Result.Failure<CategoryDto>(CategoryErrors.SlugTaken);
        }

        var existing = await categories.GetAllAsync(cancellationToken);
        var sortOrder = existing.Count == 0 ? 0 : existing.Max(category => category.SortOrder) + 1;

        var created = Category.Create(
            request.Slug,
            request.NameHe,
            request.NameEn,
            request.DescriptionHe,
            request.DescriptionEn,
            sortOrder,
            request.IsActive,
            request.IsListed);

        if (created.IsFailure)
        {
            return Result.Failure<CategoryDto>(created.Error);
        }

        categories.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dtos = await CategoryProjection.ToDtosAsync(db, [created.Value], request.Language, cancellationToken);
        return Result.Success(dtos[0]);
    }
}
