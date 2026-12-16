using GameLibrary.Algorithms;
using GameLibrary.Exceptions;
using GameLibrary.Interfaces;
using GameLibrary.Models;

namespace GameLibrary.Services;

/// <summary>Business rules for the game library: unique titles and collision-free Guid IDs.</summary>
public sealed class GameService : IActivitySource
{
    private readonly IRepository<Game> _games;

    public GameService(IRepository<Game> games)
    {
        _games = games ?? throw new ArgumentNullException(nameof(games));
    }

    public event EventHandler<ActivityEventArgs>? ActivityOccurred;

    public IReadOnlyList<Game> GetAllGames() => _games.GetAll();

    /// <summary>Games ordered by title, for menus where the user picks one from a numbered list.</summary>
    public List<Game> GetGamesByTitle()
    {
        var games = new List<Game>(_games.GetAll());
        SortingAlgorithms.InsertionSort(games, (a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
        return games;
    }

    public Game GetGame(Guid id) =>
        _games.GetById(id) ?? throw new EntityNotFoundException($"No game with ID {id}.");

    /// <summary>The game's title, or a placeholder if the game is no longer in the library.</summary>
    public string TitleOf(Guid id) => _games.GetById(id)?.Title ?? "(unknown game)";

    public Game AddGame(string title, Genre genre, int releaseYear)
    {
        string trimmed = (title ?? string.Empty).Trim();
        bool titleTaken = SearchAlgorithms
            .LinearSearch(_games.GetAll(), g => g.Title.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            .Count > 0;
        if (titleTaken)
            throw new DuplicateEntityException($"A game called '{trimmed}' is already in the library.");

        var game = new Game(Guid.NewGuid(), trimmed, genre, releaseYear); // validates title, genre, year
        _games.Add(game);
        _games.SaveChanges();

        ActivityOccurred?.Invoke(this, new ActivityEventArgs(ActivityType.GameAdded, $"Added game {game.Title} [{game.ShortId}]."));
        return game;
    }
}
