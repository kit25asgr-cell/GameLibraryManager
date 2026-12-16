using GameLibrary.Algorithms;
using GameLibrary.Exceptions;
using GameLibrary.Factories;
using GameLibrary.Interfaces;
using GameLibrary.Models;
using GameLibrary.Services;

namespace GameLibrary.Tests;

/// <summary>A repository that keeps everything in memory, so service tests never touch the disk.</summary>
public sealed class InMemoryRepository<TEntity> : IRepository<TEntity> where TEntity : Entity
{
    private readonly List<TEntity> _items = new();

    public int SaveCount { get; private set; }
    public bool FailNextSave { get; set; }
    public int Count => _items.Count;
    public bool HasUnsavedChanges { get; private set; }
    public IReadOnlyList<TEntity> GetAll() => _items.AsReadOnly();

    public TEntity? GetById(Guid id) => _items.FirstOrDefault(e => e.Id == id);

    public IReadOnlyList<TEntity> FindByIdPrefix(string idPrefix, out int comparisons) =>
        SearchAlgorithms.BinarySearchPrefix(_items, Entity.NormaliseIdText(idPrefix), e => e.IdKey, out comparisons);

    public void Add(TEntity entity)
    {
        if (GetById(entity.Id) is not null)
            throw new DuplicateEntityException("Duplicate ID.");
        _items.Add(entity);
        _items.Sort((a, b) => string.CompareOrdinal(a.IdKey, b.IdKey));
        HasUnsavedChanges = true;
    }

    public bool Remove(Guid id)
    {
        HasUnsavedChanges = true;
        return _items.RemoveAll(e => e.Id == id) > 0;
    }

    public void Load() { }

    public void SaveChanges()
    {
        HasUnsavedChanges = true; // same as the real repository: cleared only after a successful save
        if (FailNextSave)
        {
            FailNextSave = false;
            throw new DataFileException("Simulated disk failure.");
        }
        SaveCount++;
        HasUnsavedChanges = false;
    }
}

/// <summary>Collects log lines in a list so tests can check them.</summary>
public sealed class ListLogger : IAppLogger
{
    public List<string> Lines { get; } = new();
    public void Info(string message) => Lines.Add("INFO " + message);
    public void Warning(string message) => Lines.Add("WARN " + message);
    public void Error(string message, Exception? exception = null) => Lines.Add("ERROR " + message);
}

/// <summary>A clock that always returns the same time, so tests are repeatable.</summary>
public sealed class FixedClock : IClock
{
    public FixedClock(DateTime now) => Now = now;
    public DateTime Now { get; set; }
}

/// <summary>Builds services wired to in-memory repositories and a fixed clock.</summary>
public sealed class TestContext
{
    public static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0);

    public TestContext()
    {
        Players = new InMemoryRepository<Player>();
        Games = new InMemoryRepository<Game>();
        PlayerService = new PlayerService(Players, Games, new PlayerFactory(), new FixedClock(Now));
        GameService = new GameService(Games);
    }

    public InMemoryRepository<Player> Players { get; }
    public InMemoryRepository<Game> Games { get; }
    public PlayerService PlayerService { get; }
    public GameService GameService { get; }

    public Player AddCasual(string username) =>
        PlayerService.RegisterPlayer(new PlayerDetails(PlayerKind.Casual, username));

    public Player AddPro(string username, int wins = 0) =>
        PlayerService.RegisterPlayer(new PlayerDetails(PlayerKind.Pro, username, TeamName: "Team", TournamentWins: wins));

    public Game AddGame(string title = "Sky Racer") => GameService.AddGame(title, Genre.Racing, 2021);

    /// <summary>A player whose ID is chosen by the test (to control short-ID prefixes).</summary>
    public Player AddWithId(string id, string username)
    {
        var player = new CasualPlayer(Guid.Parse(id), Username.Create(username), Now);
        Players.Add(player);
        return player;
    }
}

/// <summary>A unique temporary folder, deleted when the test finishes.</summary>
public sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "GameLibraryTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }
    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        try { Directory.Delete(Path, recursive: true); } catch (IOException) { }
    }
}
