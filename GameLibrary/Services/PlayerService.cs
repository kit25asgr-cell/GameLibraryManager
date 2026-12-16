using GameLibrary.Algorithms;
using GameLibrary.Exceptions;
using GameLibrary.Factories;
using GameLibrary.Interfaces;
using GameLibrary.Models;

namespace GameLibrary.Services;

/// <summary>
/// Business rules for players: unique usernames, recording gameplay sessions, searching and
/// sorting. Each operation checks everything first and only then changes data, so a failed
/// operation leaves nothing half-done. Every change is saved straight away and announced
/// through <see cref="ActivityOccurred"/> (the logger and the console both listen).
/// </summary>
public sealed class PlayerService : IActivitySource
{
    public const int MinIdPrefixLength = 4;

    private readonly IRepository<Player> _players;
    private readonly IRepository<Game> _games;
    private readonly PlayerFactory _factory;
    private readonly IClock _clock;

    public PlayerService(IRepository<Player> players, IRepository<Game> games, PlayerFactory factory, IClock clock)
    {
        _players = players ?? throw new ArgumentNullException(nameof(players));
        _games = games ?? throw new ArgumentNullException(nameof(games));
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public event EventHandler<ActivityEventArgs>? ActivityOccurred;

    public IReadOnlyList<Player> GetAllPlayers() => _players.GetAll();

    public Player RegisterPlayer(PlayerDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        Player player = _factory.CreateNew(_clock.Now, details); // validates everything, gets a new Guid
        EnsureUsernameIsFree(player.Username, exceptPlayerId: null);

        _players.Add(player);
        _players.SaveChanges();

        Raise(ActivityType.PlayerRegistered, $"Registered {player.Kind} player {player}.", player.Id);
        return player;
    }

    /// <summary>Finds a player by full ID using binary search (inside the repository).</summary>
    public Player GetPlayer(Guid id) =>
        _players.GetById(id) ?? throw new EntityNotFoundException($"No player with ID {id}.");

    /// <summary>
    /// Finds one player from what the user typed: a full ID, a username, or the first
    /// characters of an ID (at least 4). If a short ID matches more than one player,
    /// the user is asked for more characters instead of the app guessing.
    /// </summary>
    public Player ResolvePlayer(string text)
    {
        string input = (text ?? string.Empty).Trim();
        if (input.Length == 0)
            throw new ValidationException("Enter a username or an ID.");

        if (Guid.TryParse(input, out Guid id))
            return GetPlayer(id);

        Player? byName = FindByUsername(input);
        if (byName is not null)
            return byName;

        string hex = Entity.NormaliseIdText(input);
        if (hex.Length >= MinIdPrefixLength && hex.All(Uri.IsHexDigit))
        {
            IReadOnlyList<Player> matches = _players.FindByIdPrefix(hex, out _);
            if (matches.Count == 1)
                return matches[0];
            if (matches.Count > 1)
                throw new ValidationException(
                    $"'{input}' matches {matches.Count} players ({string.Join(", ", matches)}). Type more of the ID.");
        }

        throw new EntityNotFoundException($"No player with the username or ID '{input}'.");
    }

    /// <summary>Players whose ID starts with the given characters. Binary search, reports comparisons.</summary>
    public IReadOnlyList<Player> FindByIdPrefix(string idPrefix, out int comparisons)
    {
        string hex = Entity.NormaliseIdText(idPrefix ?? string.Empty);
        if (hex.Length == 0 || !hex.All(Uri.IsHexDigit))
            throw new ValidationException("An ID only contains the characters 0-9 and a-f.");
        return _players.FindByIdPrefix(hex, out comparisons);
    }

    /// <summary>Exact username match, ignoring case (built into <see cref="Username"/>). Linear search.</summary>
    public Player? FindByUsername(string username)
    {
        Username wanted;
        try
        {
            wanted = Username.Create(username);
        }
        catch (ValidationException)
        {
            return null; // not a valid username, so no player can have it
        }
        return SearchAlgorithms.LinearSearch(_players.GetAll(), p => p.Username == wanted).FirstOrDefault();
    }

    /// <summary>All players whose username contains the text, ignoring case. Linear search.</summary>
    public List<Player> SearchByUsername(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ValidationException("Enter at least one character to search for.");
        return SearchAlgorithms.LinearSearch(_players.GetAll(), p => p.Username.Contains(text));
    }

    public SessionResult RecordSession(Guid playerId, Guid gameId, double hours, int score)
    {
        // Look everything up and validate before changing anything.
        Player player = GetPlayer(playerId);
        Game game = _games.GetById(gameId) ?? throw new EntityNotFoundException($"No game with ID {gameId}.");
        GameStats.ValidateSession(hours, score);

        SessionResult result = player.RecordSession(game, hours, score, _clock.Now);
        _players.SaveChanges();

        Raise(ActivityType.SessionRecorded, $"{player} played {game.Title} for {hours}h and scored {score}.", player.Id);
        if (result.IsNewHighScore)
        {
            Raise(ActivityType.NewHighScore,
                $"New high score for {player.Username} on {game.Title}: {score} (previous {result.PreviousHighScore}).", player.Id);
        }
        return result;
    }

    public void RenamePlayer(Guid playerId, string newUsername)
    {
        Player player = GetPlayer(playerId);
        Username username = Username.Create(newUsername);
        EnsureUsernameIsFree(username, exceptPlayerId: player.Id); // a player may change the case of their own name

        Username oldName = player.Username;
        player.Rename(username);
        _players.SaveChanges();
        Raise(ActivityType.PlayerRenamed, $"Player [{player.ShortId}] renamed from '{oldName}' to '{username}'.", player.Id);
    }

    public ProPlayer RecordTournamentWin(Guid playerId)
    {
        if (GetPlayer(playerId) is not ProPlayer pro)
            throw new ValidationException("Only Pro players can record tournament wins.");

        pro.AddTournamentWin();
        _players.SaveChanges();
        Raise(ActivityType.TournamentWin, $"{pro} now has {pro.TournamentWins} tournament win(s).", pro.Id);
        return pro;
    }

    public void DeletePlayer(Guid playerId)
    {
        Player player = GetPlayer(playerId);
        _players.Remove(playerId);
        _players.SaveChanges();
        Raise(ActivityType.PlayerDeleted, $"Deleted player {player}.", playerId);
    }

    /// <summary>A sorted copy of all players, using the manual quick sort and the chosen strategy.</summary>
    public List<Player> GetSortedPlayers(IPlayerSortStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        var copy = new List<Player>(_players.GetAll());
        SortingAlgorithms.QuickSort(copy, strategy.Compare);
        return copy;
    }

    private void EnsureUsernameIsFree(Username username, Guid? exceptPlayerId)
    {
        Player? owner = SearchAlgorithms.LinearSearch(_players.GetAll(), p => p.Username == username).FirstOrDefault();
        if (owner is not null && owner.Id != exceptPlayerId)
            throw new DuplicateEntityException($"The username '{username}' is already taken.");
    }

    private void Raise(ActivityType type, string message, Guid? playerId) =>
        ActivityOccurred?.Invoke(this, new ActivityEventArgs(type, message, playerId));
}
