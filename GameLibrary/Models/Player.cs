using GameLibrary.Exceptions;

namespace GameLibrary.Models;

/// <summary>
/// Abstract base class for all players. It holds what every player has (Guid ID, username,
/// statistics) and leaves <see cref="Kind"/> to the subclasses. <see cref="RankingPoints"/>
/// and <see cref="Describe"/> are virtual, so each subclass can give its own version
/// (polymorphism): the leaderboard calls player.RankingPoints without knowing the type.
/// </summary>
public abstract class Player : Entity
{
    // Private list: other classes can read the stats but cannot add or remove them directly.
    private readonly List<GameStats> _stats = new();

    protected Player(Guid id, Username username, DateTime joinedOn) : base(id)
    {
        Username = username ?? throw new ValidationException("Username is required.");
        JoinedOn = joinedOn;
    }

    public Username Username { get; private set; }
    public DateTime JoinedOn { get; }
    public IReadOnlyList<GameStats> Stats => _stats.AsReadOnly();

    public abstract PlayerKind Kind { get; }

    public double TotalHours => Math.Round(_stats.Sum(s => s.HoursPlayed), 2);
    public int BestScore => _stats.Count == 0 ? 0 : _stats.Max(s => s.HighScore);
    public int TotalSessions => _stats.Sum(s => s.SessionsPlayed);
    public DateTime? LastActive => _stats.Max(s => s.LastPlayed);

    /// <summary>Points used for the overall ranking: 10 per hour played plus 1 per 100 points of best score.</summary>
    public virtual int RankingPoints => (int)Math.Round(TotalHours * 10 + BestScore / 100.0);

    public GameStats? GetStatsFor(Guid gameId) => _stats.FirstOrDefault(s => s.GameId == gameId);

    /// <summary>Records a session, creating the game's stats the first time it is played.</summary>
    public SessionResult RecordSession(Game game, double hours, int score, DateTime playedAt)
    {
        ArgumentNullException.ThrowIfNull(game);
        GameStats.ValidateSession(hours, score); // validate first: nothing changes if the input is bad

        GameStats? stats = GetStatsFor(game.Id);
        if (stats is null)
        {
            stats = new GameStats(game.Id);
            _stats.Add(stats);
        }

        int previousHighScore = stats.HighScore;
        bool isNewHighScore = stats.RecordSession(hours, score, playedAt);
        return new SessionResult(this, game, stats, isNewHighScore, previousHighScore);
    }

    public void Rename(Username newUsername) =>
        Username = newUsername ?? throw new ValidationException("Username is required.");

    /// <summary>Used only by the repository when loading saved data. Rejects two entries for one game.</summary>
    internal void RestoreStats(IEnumerable<GameStats> stats)
    {
        var list = stats.ToList();
        if (list.Select(s => s.GameId).Distinct().Count() != list.Count)
            throw new ValidationException($"Player '{Username}' has the same game listed twice.");
        _stats.Clear();
        _stats.AddRange(list);
    }

    public virtual string Describe() =>
        $"{Username} ({Kind}) - ID {Id}{Environment.NewLine}" +
        $"  joined {JoinedOn:dd MMM yyyy}, {TotalHours}h over {TotalSessions} sessions, " +
        $"best score {BestScore}, {RankingPoints} ranking points";

    public override string ToString() => $"{Username} [{ShortId}]";
}
