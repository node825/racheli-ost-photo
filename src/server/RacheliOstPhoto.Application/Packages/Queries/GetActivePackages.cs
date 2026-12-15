using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Packages.Queries;

/// <summary>Active packages with their features, in sort order, for the packages page and the booking form.</summary>
public sealed record GetActivePackagesQuery(Language Language) : IRequest<Result<IReadOnlyList<PackageDto>>>;

internal sealed class GetActivePackagesHandler(IAppDbContext db)
    : IRequestHandler<GetActivePackagesQuery, Result<IReadOnlyList<PackageDto>>>
{
    public async Task<Result<IReadOnlyList<PackageDto>>> Handle(GetActivePackagesQuery request, CancellationToken cancellationToken)
    {
        // Features are auto-included by the entity configuration.
        var packages = await db.Packages
            .Where(package => package.IsActive)
            .OrderBy(package => package.SortOrder)
            .ToListAsync(cancellationToken);

        IReadOnlyList<PackageDto> dtos = packages.Select(package => package.ToDto(request.Language)).ToList();
        return Result.Success(dtos);
    }
}
