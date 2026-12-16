using GameLibrary.Reports;

namespace GameLibrary.Interfaces;

/// <summary>Writes a leaderboard report to a file in one format (TXT, CSV, ...).</summary>
public interface IReportWriter
{
    string FormatName { get; }

    /// <summary>Writes the report into the folder and returns the full path of the new file.</summary>
    string Write(LeaderboardReport report, string directory);
}
