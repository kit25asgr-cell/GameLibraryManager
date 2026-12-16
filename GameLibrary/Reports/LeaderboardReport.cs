using GameLibrary.Models;

namespace GameLibrary.Reports;

/// <summary>How popular one game is across all players.</summary>
public sealed record GameSummary(Game Game, int PlayerCount, double TotalHours, int TopScore, string? TopPlayer);

/// <summary>Everything the exported report contains. Built by <see cref="ReportService"/>.</summary>
public sealed record LeaderboardReport(
    DateTime GeneratedAt,
    int TotalPlayers,
    int TotalSessions,
    double TotalHours,
    IReadOnlyList<Player> TopScorers,
    IReadOnlyList<Player> MostActive,
    IReadOnlyList<Player> AllPlayersByRanking,
    IReadOnlyList<GameSummary> Games);
