using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Categories.Queries;

/// <summary>Every category for the admin catalog, active or not, with photo counts and covers.</summary>
public sealed record GetAllCategoriesQuery(Language Language) : IRequest<Result<IReadOnlyList<CategoryDto>>>;

internal sealed class GetAllCategoriesHandler(IAppDbContext db) : IRequestHandler<GetAllCategoriesQuery, Result<IReadOnlyList<CategoryDto>>>
{
    public async Task<Result<IReadOnlyList<CategoryDto>>> Handle(GetAllCategoriesQuery request, CancellationToken cancellationToken)
    {
        var categories = await db.Categories
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.NameEn)
            .ToListAsync(cancellationToken);

        var dtos = await CategoryProjection.ToDtosAsync(db, categories, request.Language, cancellationToken);
        return Result.Success(dtos);
    }
}
