using GameLibrary.Algorithms;
using GameLibrary.Exceptions;
using GameLibrary.Interfaces;
using GameLibrary.Models;

namespace GameLibrary.Persistence;

/// <summary>
/// Generic repository: keeps its records in a <see cref="List{T}"/> sorted by
/// <see cref="Entity.IdKey"/> and saves them through <see cref="JsonFileStore"/>.
/// Because the list is always sorted, finding by full ID or by the start of an ID uses
/// binary search. Subclasses only say how to convert between model and DTO, and may add
/// extra checks for loaded records.
/// </summary>
public abstract class JsonRepository<TEntity, TDto> : IRepository<TEntity>
    where TEntity : Entity
{
    private readonly List<TEntity> _items = new();
    private readonly JsonFileStore _store;
    private readonly string _filePath;

    protected JsonRepository(JsonFileStore store, string filePath)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
    }

    public int Count => _items.Count;

    public bool HasUnsavedChanges { get; private set; }

    public IReadOnlyList<TEntity> GetAll() => _items.AsReadOnly();

    public TEntity? GetById(Guid id)
    {
        int index = IndexOf(id);
        return index >= 0 ? _items[index] : null;
    }

    public IReadOnlyList<TEntity> FindByIdPrefix(string idPrefix, out int comparisons) =>
        SearchAlgorithms.BinarySearchPrefix(_items, Entity.NormaliseIdText(idPrefix), e => e.IdKey, out comparisons);

    public void Add(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (IndexOf(entity.Id) >= 0)
            throw new DuplicateEntityException($"A record with ID {entity.Id} already exists.");

        // Insert at the right place so the list stays sorted.
        int index = _items.FindIndex(e => string.CompareOrdinal(e.IdKey, entity.IdKey) > 0);
        if (index < 0)
            _items.Add(entity);
        else
            _items.Insert(index, entity);
        HasUnsavedChanges = true;
    }

    public bool Remove(Guid id)
    {
        int index = IndexOf(id);
        if (index < 0)
            return false;
        _items.RemoveAt(index);
        HasUnsavedChanges = true;
        return true;
    }

    public void Load()
    {
        _items.Clear();
        string fileName = Path.GetFileName(_filePath);

        foreach (TDto dto in _store.LoadList<TDto>(_filePath))
        {
            // One bad record (empty username, duplicate ID, ...) is skipped, not the whole file.
            try
            {
                TEntity entity = FromDto(dto);
                CheckCanLoad(entity, _items);
                Add(entity);
            }
            catch (GameLibraryException ex)
            {
                _store.AddWarning($"Skipped an invalid record in '{fileName}': {ex.Message}");
            }
        }
        HasUnsavedChanges = false;
    }

    /// <summary>
    /// Saves everything. If saving fails the change stays in memory and
    /// <see cref="HasUnsavedChanges"/> stays true, so the next save or app exit tries again.
    /// </summary>
    public void SaveChanges()
    {
        HasUnsavedChanges = true;
        _store.SaveList(_filePath, _items.Select(ToDto).ToList());
        HasUnsavedChanges = false;
    }

    /// <summary>Extra checks for a loaded record against the ones already loaded (e.g. unique usernames).</summary>
    protected virtual void CheckCanLoad(TEntity entity, IReadOnlyList<TEntity> alreadyLoaded) { }

    protected abstract TDto ToDto(TEntity entity);

    protected abstract TEntity FromDto(TDto dto);

    private int IndexOf(Guid id) =>
        SearchAlgorithms.BinarySearch(_items, id.ToString("N"), e => e.IdKey, StringComparer.Ordinal);
}
