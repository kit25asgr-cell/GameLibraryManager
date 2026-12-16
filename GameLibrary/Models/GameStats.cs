using GameLibrary.Exceptions;

namespace GameLibrary.Models;

/// <summary>
/// One player's statistics for one game, linked by the game's Guid. The setters are private:
/// the only way to change the numbers is <see cref="RecordSession"/>, which checks the input
/// first (encapsulation), so the stats can never hold negative hours or a lowered high score.
/// </summary>
public sealed class GameStats
{
    public const double MaxHoursPerSession = 24;
    public const int MaxScore = 999_999_999;

    public GameStats(Guid gameId)
    {
        if (gameId == Guid.Empty)
            throw new ValidationException("Game ID is required.");
        GameId = gameId;
    }

    public Guid GameId { get; }
    public double HoursPlayed { get; private set; }
    public int HighScore { get; private set; }
    public int SessionsPlayed { get; private set; }
    public DateTime? LastPlayed { get; private set; }

    /// <summary>Checks a session without changing anything. Used before any state is touched.</summary>
    public static void ValidateSession(double hours, int score)
    {
        if (double.IsNaN(hours) || double.IsInfinity(hours) || hours <= 0 || hours > MaxHoursPerSession)
            throw new ValidationException($"Hours played must be more than 0 and at most {MaxHoursPerSession}.");
        if (score < 0 || score > MaxScore)
            throw new ValidationException($"Score must be between 0 and {MaxScore:N0}.");
    }

    /// <summary>Adds one gameplay session. Returns true if the score is a new high score.</summary>
    public bool RecordSession(double hours, int score, DateTime playedAt)
    {
        ValidateSession(hours, score);

        HoursPlayed = Math.Round(HoursPlayed + hours, 2);
        SessionsPlayed++;
        LastPlayed = playedAt;

        if (score > HighScore)
        {
            HighScore = score;
            return true;
        }
        return false;
    }

    /// <summary>Rebuilds saved statistics when loading, rejecting impossible values.</summary>
    public static GameStats Restore(Guid gameId, double hoursPlayed, int highScore, int sessionsPlayed, DateTime? lastPlayed)
    {
        if (hoursPlayed < 0 || highScore < 0 || highScore > MaxScore || sessionsPlayed < 0)
            throw new ValidationException($"Saved statistics for game {gameId} contain impossible numbers.");
        if (sessionsPlayed == 0 && (hoursPlayed > 0 || highScore > 0))
            throw new ValidationException($"Saved statistics for game {gameId} have hours or a score but no sessions.");

        return new GameStats(gameId)
        {
            HoursPlayed = hoursPlayed,
            HighScore = highScore,
            SessionsPlayed = sessionsPlayed,
            LastPlayed = lastPlayed
        };
    }
}
