namespace RacheliOstPhoto.Domain.Common;

/// <summary>
/// The operations every aggregate repository offers. Commands load through repositories and persist through
/// <see cref="IUnitOfWork"/>; queries bypass repositories and read the database context directly.
/// </summary>
public interface IRepository<TEntity>
    where TEntity : Entity
{
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    void Add(TEntity entity);

    void Remove(TEntity entity);
}
