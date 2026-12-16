using System.Globalization;
using System.Text;
using GameLibrary.Exceptions;
using GameLibrary.Interfaces;
using GameLibrary.Models;

namespace GameLibrary.Reports;

/// <summary>Shared code for the writers: file naming and safe file writing.</summary>
public abstract class ReportWriterBase : IReportWriter
{
    public abstract string FormatName { get; }
    protected abstract string Extension { get; }

    public string Write(LeaderboardReport report, string directory)
    {
        ArgumentNullException.ThrowIfNull(report);
        string path = Path.Combine(directory, $"leaderboard-{report.GeneratedAt:yyyyMMdd-HHmmss}.{Extension}");
        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, BuildContent(report));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DataFileException($"Could not write the report to '{path}'.", ex);
        }
        return path;
    }

    /// <summary>Each format builds its own text (polymorphism).</summary>
    protected abstract string BuildContent(LeaderboardReport report);
}

/// <summary>A human-readable leaderboard.</summary>
public sealed class TxtReportWriter : ReportWriterBase
{
    public override string FormatName => "TXT";
    protected override string Extension => "txt";

    protected override string BuildContent(LeaderboardReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("GAME LIBRARY & PLAYER STATS - LEADERBOARD REPORT");
        sb.AppendLine($"Generated: {report.GeneratedAt:dd MMM yyyy HH:mm}");
        sb.AppendLine(new string('=', 60));
        sb.AppendLine($"Players: {report.TotalPlayers}   Sessions: {report.TotalSessions}   Hours played: {report.TotalHours}");
        sb.AppendLine();

        sb.AppendLine("TOP SCORES");
        AppendPlayers(sb, report.TopScorers, p => $"best score {p.BestScore}");
        sb.AppendLine();

        sb.AppendLine("MOST ACTIVE PLAYERS");
        AppendPlayers(sb, report.MostActive, p => $"{p.TotalHours}h over {p.TotalSessions} sessions");
        sb.AppendLine();

        sb.AppendLine("GAMES");
        if (report.Games.Count == 0)
            sb.AppendLine("  (no games in the library)");
        foreach (GameSummary g in report.Games)
        {
            string top = g.TopPlayer is null ? "no plays yet" : $"top score {g.TopScore} by {g.TopPlayer}";
            sb.AppendLine($"  {g.Game.Title} - {g.PlayerCount} player(s), {g.TotalHours}h, {top}");
        }
        return sb.ToString();
    }

    private static void AppendPlayers(StringBuilder sb, IReadOnlyList<Player> players, Func<Player, string> detail)
    {
        if (players.Count == 0)
        {
            sb.AppendLine("  (no data yet)");
            return;
        }
        for (int i = 0; i < players.Count; i++)
            sb.AppendLine($"  {i + 1,2}. {players[i].Username,-20} {detail(players[i])}");
    }
}

/// <summary>A spreadsheet-friendly table of every player, ranked by ranking points.</summary>
public sealed class CsvReportWriter : ReportWriterBase
{
    public override string FormatName => "CSV";
    protected override string Extension => "csv";

    protected override string BuildContent(LeaderboardReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Rank,PlayerId,Username,Type,RankingPoints,BestScore,TotalHours,Sessions,GamesPlayed,LastActive");
        for (int i = 0; i < report.AllPlayersByRanking.Count; i++)
        {
            Player p = report.AllPlayersByRanking[i];
            string[] fields =
            {
                (i + 1).ToString(CultureInfo.InvariantCulture),
                p.Id.ToString(),
                p.Username.Value,
                p.Kind.ToString(),
                p.RankingPoints.ToString(CultureInfo.InvariantCulture),
                p.BestScore.ToString(CultureInfo.InvariantCulture),
                p.TotalHours.ToString(CultureInfo.InvariantCulture),
                p.TotalSessions.ToString(CultureInfo.InvariantCulture),
                p.Stats.Count.ToString(CultureInfo.InvariantCulture),
                p.LastActive?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? string.Empty
            };
            sb.AppendLine(string.Join(",", fields.Select(Escape)));
        }
        return sb.ToString();
    }

    /// <summary>Wraps a field in quotes if it contains a comma, quote or new line (RFC 4180).</summary>
    public static string Escape(string field)
    {
        if (field.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0)
            return field;
        return "\"" + field.Replace("\"", "\"\"") + "\"";
    }
}
