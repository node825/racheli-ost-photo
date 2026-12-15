using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

/// <summary>Shared implementation of <see cref="IRepository{TEntity}"/>; aggregate repositories add their own queries.</summary>
internal abstract class Repository<TEntity>(AppDbContext context) : IRepository<TEntity>
    where TEntity : Entity
{
    protected AppDbContext Context { get; } = context;

    protected DbSet<TEntity> Set => Context.Set<TEntity>();

    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    public void Add(TEntity entity) => Set.Add(entity);

    public void Remove(TEntity entity) => Set.Remove(entity);
}
