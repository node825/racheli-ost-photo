using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Tests.Fakes;

/// <summary>Counts how often a handler asked to persist. Entities live in the fake repositories, so there is nothing to write.</summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}
