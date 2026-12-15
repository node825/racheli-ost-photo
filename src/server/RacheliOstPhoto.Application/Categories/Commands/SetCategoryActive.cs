using FluentValidation;
using RacheliOstPhoto.Application.Categories.Queries;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Categories.Commands;

/// <summary>Deactivating hides the category and its photos from the public site and blocks new publishing in it.</summary>
public sealed record SetCategoryActiveCommand(Guid Id, bool IsActive, Language Language) : IRequest<Result<CategoryDto>>;

internal sealed class SetCategoryActiveValidator : AbstractValidator<SetCategoryActiveCommand>
{
    public SetCategoryActiveValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
    }
}

internal sealed class SetCategoryActiveHandler(ICategoryRepository categories, IAppDbContext db, IUnitOfWork unitOfWork)
    : IRequestHandler<SetCategoryActiveCommand, Result<CategoryDto>>
{
    public async Task<Result<CategoryDto>> Handle(SetCategoryActiveCommand request, CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(request.Id, cancellationToken);
        if (category is null)
        {
            return Result.Failure<CategoryDto>(CategoryErrors.NotFound);
        }

        category.SetActive(request.IsActive);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dtos = await CategoryProjection.ToDtosAsync(db, [category], request.Language, cancellationToken);
        return Result.Success(dtos[0]);
    }
}
