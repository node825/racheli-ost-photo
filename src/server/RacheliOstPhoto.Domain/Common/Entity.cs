namespace RacheliOstPhoto.Domain.Common;

/// <summary>
/// Base type for every persisted entity: a time-ordered id generated in the domain, plus UTC audit timestamps
/// that the persistence layer fills in when it saves changes (see AppDbContext.SaveChangesAsync).
/// </summary>
public abstract class Entity
{
    /// <summary>GUID version 7: sortable by creation time, so no database round-trip is needed for ids.</summary>
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    /// <summary>UTC. Set once by the persistence layer when the entity is first saved.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>UTC. Set by the persistence layer on every save that changed the entity.</summary>
    public DateTime UpdatedAt { get; private set; }
}
