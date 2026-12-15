using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Packages;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.SiteSettings;
using SiteSettingsEntity = RacheliOstPhoto.Domain.SiteSettings.SiteSettings;

namespace RacheliOstPhoto.Application.Tests.Fakes;

internal sealed class FakeCategoryRepository : InMemoryRepository<Category>, ICategoryRepository
{
    public Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(category => category.Slug == slug));

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Items.Any(category => category.Slug == slug));

    public Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Category>>(Items.ToList());
}

internal sealed class FakePhotoRepository : InMemoryRepository<Photo>, IPhotoRepository
{
    public Task<IReadOnlyList<Photo>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Photo>>(Items.Where(photo => ids.Contains(photo.Id)).ToList());

    public Task<IReadOnlySet<Guid>> GetPublishedIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<Guid>>(Items.Where(photo => photo.IsPublished && ids.Contains(photo.Id)).Select(photo => photo.Id).ToHashSet());

    public Task<int> CountPublishedInCategoryAsync(Guid categoryId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.Count(photo => photo.CategoryId == categoryId && photo.IsPublished));

    public Task<int> CountInCategoryAsync(Guid categoryId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.Count(photo => photo.CategoryId == categoryId));

    public Task<int> GetNextSortOrderAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        var inCategory = Items.Where(photo => photo.CategoryId == categoryId).ToList();
        return Task.FromResult(inCategory.Count == 0 ? 0 : inCategory.Max(photo => photo.SortOrder) + 1);
    }
}

internal sealed class FakeBookingRequestRepository : InMemoryRepository<BookingRequest>, IBookingRequestRepository
{
    /// <summary>The number the next booking receives; the real repository starts at 1001.</summary>
    public int NextReferenceNumber { get; set; } = 1001;

    public Task<int> GetNextReferenceNumberAsync(CancellationToken cancellationToken) =>
        Task.FromResult(NextReferenceNumber);
}

internal sealed class FakePackageRepository : InMemoryRepository<Package>, IPackageRepository
{
    public Task<Package?> GetWithFeaturesAsync(Guid id, CancellationToken cancellationToken) => GetByIdAsync(id, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Items.Any(package => package.Slug == slug));

    public Task<IReadOnlyList<Package>> GetAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Package>>(Items.ToList());
}

/// <summary>There is one settings row or none; <see cref="Settings"/> is null until the seeder (or a test) creates it.</summary>
internal sealed class FakeSiteSettingsRepository(SiteSettingsEntity? settings = null) : ISiteSettingsRepository
{
    public SiteSettingsEntity? Settings { get; private set; } = settings;

    public Task<SiteSettingsEntity?> GetAsync(CancellationToken cancellationToken) => Task.FromResult(Settings);

    public void Add(SiteSettingsEntity settings) => Settings = settings;
}
