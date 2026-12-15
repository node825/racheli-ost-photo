using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Tests.Fakes;

/// <summary>
/// The shared part of every fake repository: a list of entities looked up by id. Because the same object instance
/// is handed back, a test can assert on the entity it seeded after the handler changed it.
/// </summary>
internal abstract class InMemoryRepository<TEntity> : IRepository<TEntity>
    where TEntity : Entity
{
    public List<TEntity> Items { get; } = [];

    public List<TEntity> Added { get; } = [];

    public List<TEntity> Removed { get; } = [];

    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(entity => entity.Id == id));

    public void Add(TEntity entity)
    {
        Items.Add(entity);
        Added.Add(entity);
    }

    public void Remove(TEntity entity)
    {
        Items.Remove(entity);
        Removed.Add(entity);
    }

    /// <summary>Fluent seeding: <c>new FakePhotoRepository().With(photoA, photoB)</c>.</summary>
    public TRepository With<TRepository>(params TEntity[] entities)
        where TRepository : InMemoryRepository<TEntity>
    {
        Items.AddRange(entities);
        return (TRepository)this;
    }
}
