namespace RacheliOstPhoto.Domain.Common;

/// <summary>Persists all changes tracked during one command as a single transaction.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
