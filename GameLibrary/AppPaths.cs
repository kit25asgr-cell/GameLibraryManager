namespace GameLibrary;

/// <summary>Where the app keeps its files: a "data" folder next to the program.</summary>
public sealed class AppPaths
{
    public AppPaths(string baseDirectory)
    {
        DataDirectory = Path.Combine(baseDirectory, "data");
        PlayersFile = Path.Combine(DataDirectory, "players.json");
        GamesFile = Path.Combine(DataDirectory, "games.json");
        LogFile = Path.Combine(DataDirectory, "activity_log.txt");
        ReportsDirectory = Path.Combine(DataDirectory, "reports");
        LockFile = Path.Combine(DataDirectory, ".lock");
    }

    public string DataDirectory { get; }
    public string PlayersFile { get; }
    public string GamesFile { get; }
    public string LogFile { get; }
    public string ReportsDirectory { get; }
    public string LockFile { get; }

    public static AppPaths Default() => new(AppContext.BaseDirectory);
}
