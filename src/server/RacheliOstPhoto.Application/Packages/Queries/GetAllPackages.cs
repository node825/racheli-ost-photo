using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Packages.Queries;

/// <summary>Every package for the admin catalog, active or not.</summary>
public sealed record GetAllPackagesQuery(Language Language) : IRequest<Result<IReadOnlyList<PackageDto>>>;

internal sealed class GetAllPackagesHandler(IAppDbContext db) : IRequestHandler<GetAllPackagesQuery, Result<IReadOnlyList<PackageDto>>>
{
    public async Task<Result<IReadOnlyList<PackageDto>>> Handle(GetAllPackagesQuery request, CancellationToken cancellationToken)
    {
        var packages = await db.Packages
            .OrderBy(package => package.SortOrder)
            .ToListAsync(cancellationToken);

        IReadOnlyList<PackageDto> dtos = packages.Select(package => package.ToDto(request.Language)).ToList();
        return Result.Success(dtos);
    }
}
