using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Categories.Queries;

/// <summary>Active, listed categories for gallery cards and chips, with cover photo and published count.</summary>
public sealed record GetActiveCategoriesQuery(Language Language) : IRequest<Result<IReadOnlyList<CategoryDto>>>;

internal sealed class GetActiveCategoriesHandler(IAppDbContext db)
    : IRequestHandler<GetActiveCategoriesQuery, Result<IReadOnlyList<CategoryDto>>>
{
    public async Task<Result<IReadOnlyList<CategoryDto>>> Handle(GetActiveCategoriesQuery request, CancellationToken cancellationToken)
    {
        var categories = await db.Categories
            .Where(category => category.IsActive && category.IsListed)
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.NameEn)
            .ToListAsync(cancellationToken);

        var dtos = await CategoryProjection.ToDtosAsync(db, categories, request.Language, cancellationToken);
        return Result.Success(dtos);
    }
}
