using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

internal sealed class PackageRepository(AppDbContext context) : Repository<Package>(context), IPackageRepository
{
    // Features are auto-included (see PackageConfiguration), so every load brings them along.
    public Task<Package?> GetWithFeaturesAsync(Guid id, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(package => package.Id == id, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        Set.AnyAsync(package => package.Slug == slug, cancellationToken);

    public async Task<IReadOnlyList<Package>> GetAllAsync(CancellationToken cancellationToken) =>
        await Set.OrderBy(package => package.SortOrder).ToListAsync(cancellationToken);
}
