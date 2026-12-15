using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Categories.Queries;

/// <summary>One active category by slug. Unlisted categories are reachable here (the About page uses one).</summary>
public sealed record GetCategoryBySlugQuery(string Slug, Language Language) : IRequest<Result<CategoryDto>>;

internal sealed class GetCategoryBySlugValidator : AbstractValidator<GetCategoryBySlugQuery>
{
    public GetCategoryBySlugValidator()
    {
        RuleFor(query => query.Slug).Must(Slugs.IsValid).WithErrorCode("category.slug.invalid");
    }
}

internal sealed class GetCategoryBySlugHandler(IAppDbContext db) : IRequestHandler<GetCategoryBySlugQuery, Result<CategoryDto>>
{
    public async Task<Result<CategoryDto>> Handle(GetCategoryBySlugQuery request, CancellationToken cancellationToken)
    {
        var category = await db.Categories
            .FirstOrDefaultAsync(c => c.Slug == request.Slug && c.IsActive, cancellationToken);

        if (category is null)
        {
            return Result.Failure<CategoryDto>(CategoryErrors.NotFound);
        }

        var dtos = await CategoryProjection.ToDtosAsync(db, [category], request.Language, cancellationToken);
        return Result.Success(dtos[0]);
    }
}
