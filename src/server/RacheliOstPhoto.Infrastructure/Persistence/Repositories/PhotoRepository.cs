using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

internal sealed class PhotoRepository(AppDbContext context) : Repository<Photo>(context), IPhotoRepository
{
    public async Task<IReadOnlyList<Photo>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await Set.Where(photo => ids.Contains(photo.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<Guid>> GetPublishedIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        var published = await Set
            .Where(photo => photo.IsPublished && ids.Contains(photo.Id))
            .Select(photo => photo.Id)
            .ToListAsync(cancellationToken);

        return published.ToHashSet();
    }

    public Task<int> CountPublishedInCategoryAsync(Guid categoryId, CancellationToken cancellationToken) =>
        Set.CountAsync(photo => photo.CategoryId == categoryId && photo.IsPublished, cancellationToken);

    public Task<int> CountInCategoryAsync(Guid categoryId, CancellationToken cancellationToken) =>
        Set.CountAsync(photo => photo.CategoryId == categoryId, cancellationToken);

    public async Task<int> GetNextSortOrderAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        var max = await Set
            .Where(photo => photo.CategoryId == categoryId)
            .Select(photo => (int?)photo.SortOrder)
            .MaxAsync(cancellationToken);

        return (max ?? -1) + 1;
    }
}
