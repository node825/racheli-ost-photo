using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Photos;

public interface IPhotoRepository : IRepository<Photo>
{
    Task<IReadOnlyList<Photo>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>Which of the given ids belong to published photos. Used to validate hero and cover choices.</summary>
    Task<IReadOnlySet<Guid>> GetPublishedIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task<int> CountPublishedInCategoryAsync(Guid categoryId, CancellationToken cancellationToken);

    Task<int> CountInCategoryAsync(Guid categoryId, CancellationToken cancellationToken);

    /// <summary>The sort order a new photo in the category should receive: one past the current maximum.</summary>
    Task<int> GetNextSortOrderAsync(Guid categoryId, CancellationToken cancellationToken);
}
