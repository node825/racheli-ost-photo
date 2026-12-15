using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Packages;

public interface IPackageRepository : IRepository<Package>
{
    /// <summary>Loads the package together with its features.</summary>
    Task<Package?> GetWithFeaturesAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken);

    Task<IReadOnlyList<Package>> GetAllAsync(CancellationToken cancellationToken);
}
