using GameLibrary.Models;

namespace GameLibrary.Interfaces;

/// <summary>
/// Repository pattern: the services ask for data through this interface and never
/// touch files directly. The real implementation stores JSON; the unit tests use an
/// in-memory version, which is only possible because the services depend on the interface.
/// </summary>
public interface IRepository<TEntity> where TEntity : Entity
{
    int Count { get; }

    /// <summary>True when a change could not be saved yet (the app retries on the next save and on exit).</summary>
    bool HasUnsavedChanges { get; }

    /// <summary>All records, ordered by ID.</summary>
    IReadOnlyList<TEntity> GetAll();

    /// <summary>The record with this ID, or null. Binary search.</summary>
    TEntity? GetById(Guid id);

    /// <summary>All records whose ID starts with the given hex characters. Binary search.</summary>
    IReadOnlyList<TEntity> FindByIdPrefix(string idPrefix, out int comparisons);

    void Add(TEntity entity);

    bool Remove(Guid id);

    /// <summary>Reads the records from storage, replacing what is in memory.</summary>
    void Load();

    /// <summary>Writes the records in memory to storage.</summary>
    void SaveChanges();
}
