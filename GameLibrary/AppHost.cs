using GameLibrary.Exceptions;
using GameLibrary.Factories;
using GameLibrary.Interfaces;
using GameLibrary.Logging;
using GameLibrary.Models;
using GameLibrary.Persistence;
using GameLibrary.Reports;
using GameLibrary.Services;
using GameLibrary.UI;

namespace GameLibrary;

/// <summary>
/// Composition root and safety net. It is the only place that knows the concrete classes:
/// it creates every object, connects them, and runs the app. It also makes sure that
/// <list type="bullet">
/// <item>only one copy of the app uses the data folder at a time,</item>
/// <item>Ctrl+C and unexpected crashes are logged and unsaved changes get one more save attempt,</item>
/// <item>the process returns a meaningful exit code (0 = fine, 1 = could not start or crashed).</item>
/// </list>
/// </summary>
public static class AppHost
{
    public static int Run(AppPaths paths, TextReader input, TextWriter output)
    {
        IClock clock = new SystemClock();
        IAppLogger logger = new FileLogger(paths.LogFile, clock);

        SingleInstanceLock instanceLock;
        try
        {
            instanceLock = SingleInstanceLock.Acquire(paths.LockFile);
        }
        catch (DataFolderLockedException ex)
        {
            output.WriteLine(ex.Message);
            logger.Warning("Start refused: the data folder is in use by another copy of the app.");
            return 1;
        }

        using (instanceLock)
        {
            logger.Info("Application started.");
            var factory = new PlayerFactory();
            var store = new JsonFileStore(logger, clock);
            var games = new GameRepository(store, paths.GamesFile);
            var players = new PlayerRepository(store, paths.PlayersFile, factory);

            try
            {
                games.Load();
                players.Load();
            }
            catch (DataFileException ex)
            {
                // e.g. a file from a newer version: stop without touching anything.
                output.WriteLine($"Cannot start: {ex.Message}");
                logger.Error("Start aborted while loading data.", ex);
                return 1;
            }

            ReportOrphanedStats(players, games, store);
            logger.Info($"Loaded {players.Count} player(s) and {games.Count} game(s).");

            var gameService = new GameService(games);
            var playerService = new PlayerService(players, games, factory, clock);
            var logListener = new ActivityLogListener(logger);
            logListener.Subscribe(gameService);
            logListener.Subscribe(playerService);

            var reportService = new ReportService(playerService, gameService, logger);
            IReportWriter[] writers = { new TxtReportWriter(), new CsvReportWriter() };

            // Last chance to save if the user presses Ctrl+C or something unexpected crashes the app.
            void SaveUnsaved(string reason)
            {
                logger.Warning($"{reason}: saving any unsaved changes.");
                SaveIfNeeded(players, logger);
                SaveIfNeeded(games, logger);
            }
            Console.CancelKeyPress += (_, _) => SaveUnsaved("Ctrl+C pressed");
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                logger.Error("Unhandled error, the app is closing.", e.ExceptionObject as Exception);
                SaveUnsaved("Crash");
            };

            var app = new GameLibraryApp(playerService, gameService, reportService, writers, store, logger, paths,
                new ConsoleInput(input, output), output);
            app.Run();

            // Every change is saved as it happens; this retries any save that failed earlier.
            bool allSaved = SaveIfNeeded(players, logger) & SaveIfNeeded(games, logger);
            if (!allSaved)
                output.WriteLine("Warning: some changes could not be saved. See the log file for details.");
            logger.Info("Application closed.");
            return 0;
        }
    }

    private static bool SaveIfNeeded<T>(IRepository<T> repository, IAppLogger logger) where T : Entity
    {
        if (!repository.HasUnsavedChanges)
            return true;
        try
        {
            repository.SaveChanges();
            logger.Info($"Saved changes for {typeof(T).Name} that had failed to save earlier.");
            return true;
        }
        catch (DataFileException ex)
        {
            logger.Error($"Final save of {typeof(T).Name} data failed.", ex);
            return false;
        }
    }

    /// <summary>Warns about statistics that point at a game that is not in the library (e.g. after a hand edit).</summary>
    private static void ReportOrphanedStats(IRepository<Player> players, IRepository<Game> games, JsonFileStore store)
    {
        int orphaned = players.GetAll().SelectMany(p => p.Stats).Count(s => games.GetById(s.GameId) is null);
        if (orphaned > 0)
            store.AddWarning($"{orphaned} statistic record(s) refer to games that are not in the library. " +
                             "They are kept and shown as '(unknown game)'.");
    }
}
