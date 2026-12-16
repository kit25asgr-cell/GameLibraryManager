using GameLibrary.Interfaces;
using GameLibrary.Models;
using GameLibrary.Services;
using GameLibrary.Sorting;

namespace GameLibrary.Reports;

/// <summary>Builds the leaderboard from the real data and exports it with one or more writers.</summary>
public sealed class ReportService
{
    private readonly PlayerService _players;
    private readonly GameService _games;
    private readonly IAppLogger _logger;

    public ReportService(PlayerService players, GameService games, IAppLogger logger)
    {
        _players = players ?? throw new ArgumentNullException(nameof(players));
        _games = games ?? throw new ArgumentNullException(nameof(games));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>Top players by best score (only players who have scored).</summary>
    public List<Player> TopScorers(int count) =>
        _players.GetSortedPlayers(new ByHighScoreStrategy()).Where(p => p.BestScore > 0).Take(count).ToList();

    /// <summary>Most active players by total hours (only players who have played).</summary>
    public List<Player> MostActive(int count) =>
        _players.GetSortedPlayers(new ByHoursPlayedStrategy()).Where(p => p.TotalHours > 0).Take(count).ToList();

    public LeaderboardReport BuildLeaderboard(int topCount = 5)
    {
        if (topCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(topCount), "Top count must be positive.");

        IReadOnlyList<Player> players = _players.GetAllPlayers();
        var games = _games.GetAllGames().Select(game =>
        {
            var played = players
                .Select(p => (Player: p, Stats: p.GetStatsFor(game.Id)))
                .Where(x => x.Stats is not null)
                .ToList();
            var best = played.OrderByDescending(x => x.Stats!.HighScore).FirstOrDefault();
            return new GameSummary(
                game,
                played.Count,
                Math.Round(played.Sum(x => x.Stats!.HoursPlayed), 2),
                best.Stats?.HighScore ?? 0,
                best.Player?.Username.Value);
        }).ToList();

        return new LeaderboardReport(
            DateTime.Now,
            players.Count,
            players.Sum(p => p.TotalSessions),
            Math.Round(players.Sum(p => p.TotalHours), 2),
            TopScorers(topCount),
            MostActive(topCount),
            _players.GetSortedPlayers(new ByRankingPointsStrategy()),
            games);
    }

    /// <summary>Writes the report with every writer and returns the created file paths.</summary>
    public List<string> Export(LeaderboardReport report, IEnumerable<IReportWriter> writers, string directory)
    {
        var paths = new List<string>();
        foreach (IReportWriter writer in writers)
        {
            string path = writer.Write(report, directory);
            _logger.Info($"ReportExported: {writer.FormatName} report saved to '{path}'.");
            paths.Add(path);
        }
        return paths;
    }
}
