using GameLibrary.Algorithms;
using GameLibrary.Exceptions;
using GameLibrary.Factories;
using GameLibrary.Interfaces;
using GameLibrary.Models;
using GameLibrary.Persistence;
using GameLibrary.Reports;
using GameLibrary.Services;
using GameLibrary.Sorting;

namespace GameLibrary.UI;

/// <summary>
/// The console front end. Each menu option is a short method that reads input, calls a
/// service and prints the result. No business rules live here.
///
/// Error prevention, not just error handling:
/// <list type="bullet">
/// <item>Games and options are picked from numbered lists, so there is no ID to mistype.</item>
/// <item>Players are found by username or the first few characters of their ID. A wrong
/// entry asks again instead of ending the option.</item>
/// <item>Pressing Enter on an empty prompt cancels the option safely.</item>
/// <item>Deleting asks for confirmation and shows exactly who will be deleted.</item>
/// </list>
/// </summary>
public sealed class GameLibraryApp
{
    private const int BenchmarkSize = 3000;

    private readonly PlayerService _players;
    private readonly GameService _games;
    private readonly ReportService _reports;
    private readonly IReadOnlyList<IReportWriter> _reportWriters;
    private readonly JsonFileStore _store;
    private readonly IAppLogger _logger;
    private readonly AppPaths _paths;
    private readonly ConsoleInput _input;
    private readonly TextWriter _out;

    public GameLibraryApp(
        PlayerService players,
        GameService games,
        ReportService reports,
        IReadOnlyList<IReportWriter> reportWriters,
        JsonFileStore store,
        IAppLogger logger,
        AppPaths paths,
        ConsoleInput input,
        TextWriter output)
    {
        _players = players;
        _games = games;
        _reports = reports;
        _reportWriters = reportWriters;
        _store = store;
        _logger = logger;
        _paths = paths;
        _input = input;
        _out = output;
    }

    public void Run()
    {
        _out.WriteLine("Welcome to the Game Library & Player Stats Manager");
        _out.WriteLine($"Data folder: {_paths.DataDirectory}");
        foreach (string warning in _store.Warnings)
            _out.WriteLine($"  ! {warning}");

        try
        {
            OfferSampleData();

            // Second observer: the console celebrates new high scores.
            _players.ActivityOccurred += (_, e) =>
            {
                if (e.Type == ActivityType.NewHighScore)
                    _out.WriteLine($"  *** NEW HIGH SCORE! {e.Message} ***");
            };

            var menu = new ConsoleMenu("GAME LIBRARY & PLAYER STATS", BuildOptions(), _input, _out, _logger);
            menu.Run();
        }
        catch (EndOfStreamException)
        {
            _out.WriteLine();
            _out.WriteLine("Input closed.");
        }
        _out.WriteLine("All data is saved. Goodbye!");
    }

    private IReadOnlyList<MenuOption> BuildOptions() => new[]
    {
        new MenuOption("1", "Register a new player", RegisterPlayer),
        new MenuOption("2", "Add a game to the library", AddGame),
        new MenuOption("3", "Record a gameplay session", RecordSession),
        new MenuOption("4", "View all players", ViewAllPlayers),
        new MenuOption("5", "Find a player by ID (binary search)", FindById),
        new MenuOption("6", "Search players by username (linear search)", SearchByUsername),
        new MenuOption("7", "Sort players", SortPlayers),
        new MenuOption("8", "Leaderboards (top scores / most active)", ShowLeaderboards),
        new MenuOption("9", "Export report (TXT + CSV)", ExportReport),
        new MenuOption("10", "Update a player (rename / tournament win)", UpdatePlayer),
        new MenuOption("11", "Delete a player", DeletePlayer),
        new MenuOption("12", "View game library", ViewGames),
        new MenuOption("13", "Compare sorting algorithms", CompareSorts)
    };

    private void OfferSampleData()
    {
        if (_players.GetAllPlayers().Count > 0 || _games.GetAllGames().Count > 0)
            return;
        if (_input.Confirm("No saved data found. Load sample players and games?"))
        {
            SampleData.Seed(_players, _games);
            _out.WriteLine($"Loaded {_games.GetAllGames().Count} games and {_players.GetAllPlayers().Count} players.");
        }
    }

    // ---- 1. Register --------------------------------------------------------------

    private void RegisterPlayer()
    {
        // Check the username before asking anything else, so the user is not asked
        // for a team name only to be told the username was wrong.
        string username = ReadUntilValid(
            $"Username ({Username.MinLength}-{Username.MaxLength} letters, digits or _; Enter to cancel): ",
            text =>
            {
                Username.Create(text);
                if (_players.FindByUsername(text) is not null)
                    throw new DuplicateEntityException($"The username '{text.Trim()}' is already taken.");
                return text;
            });

        PlayerKind kind = _input.ReadEnum<PlayerKind>("Player type:");
        PlayerDetails details = kind == PlayerKind.Pro
            ? new PlayerDetails(kind, username, TeamName: _input.ReadRequired($"Team name (max {ProPlayer.MaxTeamNameLength} characters): "))
            : new PlayerDetails(kind, username, FavouriteGenre: _input.ReadOptionalEnum<Genre>("Favourite genre:"));

        Player player = _players.RegisterPlayer(details);
        _out.WriteLine($"Registered {player.Kind} player {player.Username}.");
        _out.WriteLine($"  ID: {player.Id}  (short ID: {player.ShortId})");
    }

    // ---- 2. Add game ----------------------------------------------------------------

    private void AddGame()
    {
        string title = ReadUntilValid($"Title (max {Game.MaxTitleLength} characters; Enter to cancel): ", text =>
        {
            if (_games.GetAllGames().Any(g => g.Title.Equals(text.Trim(), StringComparison.OrdinalIgnoreCase)))
                throw new DuplicateEntityException($"'{text.Trim()}' is already in the library.");
            return text;
        });
        Genre genre = _input.ReadEnum<Genre>("Genre:");
        int year = _input.ReadInt("Release year: ", Game.FirstReleaseYear, DateTime.Now.Year + 1);
        Game game = _games.AddGame(title, genre, year);
        _out.WriteLine($"Added {game} with short ID {game.ShortId}.");
    }

    // ---- 3. Record session ------------------------------------------------------------

    private void RecordSession()
    {
        if (_games.GetAllGames().Count == 0)
        {
            _out.WriteLine("Add a game to the library first (option 2).");
            return;
        }

        Player player = SelectPlayer();
        _out.WriteLine($"Player: {player}");
        Game game = SelectGame();
        double hours = _input.ReadDouble($"Hours played (up to {GameStats.MaxHoursPerSession}): ", 0, GameStats.MaxHoursPerSession);
        int score = _input.ReadInt("Score: ", 0, GameStats.MaxScore);

        SessionResult result = _players.RecordSession(player.Id, game.Id, hours, score);
        _out.WriteLine($"Session saved. {game.Title}: {result.Stats.HoursPlayed}h total, " +
                       $"{result.Stats.SessionsPlayed} session(s), high score {result.Stats.HighScore}.");
    }

    // ---- 4. View all ------------------------------------------------------------------

    private void ViewAllPlayers() => PrintPlayerTable(_players.GetSortedPlayers(new ByUsernameStrategy()));

    // ---- 5. Binary search by ID ---------------------------------------------------------

    private void FindById()
    {
        string text = _input.ReadLine("Player ID or its first characters (e.g. 3f2a; Enter to cancel): ");
        if (text.Length == 0)
            throw new OperationCancelledByUserException();

        IReadOnlyList<Player> matches = _players.FindByIdPrefix(text, out int comparisons);
        _out.WriteLine($"Binary search compared {comparisons} of {_players.GetAllPlayers().Count} player ID(s).");

        if (matches.Count == 0)
            _out.WriteLine($"No player ID starts with '{text}'.");
        else if (matches.Count == 1)
            PrintPlayerDetails(matches[0]);
        else
        {
            _out.WriteLine($"{matches.Count} players have an ID starting with '{text}'. Type more characters to pick one:");
            PrintPlayerTable(matches);
        }
    }

    // ---- 6. Linear search by username -----------------------------------------------------

    private void SearchByUsername()
    {
        string text = _input.ReadRequired("Username contains: ");
        List<Player> matches = _players.SearchByUsername(text);
        _out.WriteLine($"Linear search checked all {_players.GetAllPlayers().Count} player(s) and found {matches.Count}.");
        if (matches.Count == 1)
            PrintPlayerDetails(matches[0]);
        else
            PrintPlayerTable(matches);
    }

    // ---- 7. Sort --------------------------------------------------------------------------

    private void SortPlayers()
    {
        IPlayerSortStrategy strategy = ChooseStrategy();
        _out.WriteLine($"Sorted by {strategy.Name} using manual quick sort:");
        PrintPlayerTable(_players.GetSortedPlayers(strategy));
    }

    // ---- 8. Leaderboards --------------------------------------------------------------------

    private void ShowLeaderboards()
    {
        int count = _input.ReadInt("How many players per list (1-20): ", 1, 20);

        _out.WriteLine();
        _out.WriteLine("TOP SCORES");
        PrintRanked(_reports.TopScorers(count), p => $"best score {p.BestScore}");

        _out.WriteLine();
        _out.WriteLine("MOST ACTIVE PLAYERS");
        PrintRanked(_reports.MostActive(count), p => $"{p.TotalHours}h over {p.TotalSessions} sessions");
    }

    // ---- 9. Export ------------------------------------------------------------------------

    private void ExportReport()
    {
        LeaderboardReport report = _reports.BuildLeaderboard();
        foreach (string path in _reports.Export(report, _reportWriters, _paths.ReportsDirectory))
            _out.WriteLine($"Saved: {path}");
    }

    // ---- 10. Update -----------------------------------------------------------------------

    private void UpdatePlayer()
    {
        Player player = SelectPlayer();
        _out.WriteLine(player.Describe());
        _out.WriteLine("  1. Rename");
        if (player is ProPlayer)
            _out.WriteLine("  2. Record a tournament win");
        int choice = _input.ReadInt("Choose: ", 1, player is ProPlayer ? 2 : 1);

        if (choice == 1)
        {
            string newName = ReadUntilValid("New username (Enter to cancel): ", text =>
            {
                Username wanted = Username.Create(text);
                Player? owner = _players.FindByUsername(text);
                if (owner is not null && owner.Id != player.Id)
                    throw new DuplicateEntityException($"The username '{wanted}' is already taken.");
                return text;
            });
            _players.RenamePlayer(player.Id, newName);
            _out.WriteLine($"Renamed to {player.Username}.");
        }
        else
        {
            ProPlayer pro = _players.RecordTournamentWin(player.Id);
            _out.WriteLine($"{pro.Username} now has {pro.TournamentWins} tournament win(s) and {pro.RankingPoints} ranking points.");
        }
    }

    // ---- 11. Delete -----------------------------------------------------------------------

    private void DeletePlayer()
    {
        Player player = SelectPlayer();
        _out.WriteLine(player.Describe());
        if (_input.Confirm($"Delete {player.Username} and all their statistics? This cannot be undone"))
        {
            _players.DeletePlayer(player.Id);
            _out.WriteLine("Player deleted.");
        }
        else
        {
            _out.WriteLine("Cancelled. Nothing was deleted.");
        }
    }

    // ---- 12. Games ------------------------------------------------------------------------

    private void ViewGames()
    {
        List<Game> games = _games.GetGamesByTitle();
        if (games.Count == 0)
        {
            _out.WriteLine("The library is empty.");
            return;
        }
        _out.WriteLine($"{"Short ID",-9} {"Title",-24} {"Genre",-9} Year");
        foreach (Game g in games)
            _out.WriteLine($"{g.ShortId,-9} {g.Title,-24} {g.Genre,-9} {g.ReleaseYear}");
    }

    // ---- 13. Sort comparison ----------------------------------------------------------------

    private void CompareSorts()
    {
        IReadOnlyList<Player> all = _players.GetAllPlayers();
        if (all.Count == 0)
        {
            _out.WriteLine("Register some players first.");
            return;
        }

        IPlayerSortStrategy strategy = ChooseStrategy();
        _out.WriteLine($"Sorting {BenchmarkSize} records built from your {all.Count} players by {strategy.Name}...");
        foreach (SortTiming timing in SortBenchmark.Run(all, strategy, BenchmarkSize))
        {
            string check = timing.MatchesBuiltIn ? "same order as built-in" : "DIFFERENT ORDER";
            _out.WriteLine($"  {timing.Algorithm,-26} {timing.Milliseconds,10:F3} ms   {check}");
        }
        _out.WriteLine("Quick sort and List.Sort are O(n log n); insertion sort is O(n^2), so it slows down most as the list grows.");
    }

    // ---- Selection helpers (error prevention) ---------------------------------------------------

    /// <summary>Asks until a player is found. Accepts a username, a full ID or the first 4+ characters of an ID.</summary>
    private Player SelectPlayer() =>
        ReadUntilValid("Player username or ID (Enter to cancel): ", text => _players.ResolvePlayer(text));

    /// <summary>Shows the games as a numbered list. The user types a number, never an ID.</summary>
    private Game SelectGame()
    {
        List<Game> games = _games.GetGamesByTitle();
        _out.WriteLine("Games:");
        for (int i = 0; i < games.Count; i++)
            _out.WriteLine($"  {i + 1,2}. {games[i].Title} ({games[i].Genre})");
        _out.WriteLine("   0. Cancel");
        int choice = _input.ReadInt("Choose a game: ", 0, games.Count);
        if (choice == 0)
            throw new OperationCancelledByUserException();
        return games[choice - 1];
    }

    /// <summary>
    /// Asks the question again until <paramref name="parse"/> accepts the answer.
    /// An empty answer cancels. Rule-breaking input is explained and re-asked, not fatal.
    /// </summary>
    private T ReadUntilValid<T>(string prompt, Func<string, T> parse)
    {
        while (true)
        {
            string text = _input.ReadLine(prompt);
            if (text.Length == 0)
                throw new OperationCancelledByUserException();
            try
            {
                return parse(text);
            }
            catch (GameLibraryException ex) when (ex is ValidationException or DuplicateEntityException or EntityNotFoundException)
            {
                _out.WriteLine($"  ! {ex.Message}");
            }
        }
    }

    private IPlayerSortStrategy ChooseStrategy()
    {
        IReadOnlyList<IPlayerSortStrategy> strategies = PlayerSortStrategies.All;
        _out.WriteLine("Sort by:");
        for (int i = 0; i < strategies.Count; i++)
            _out.WriteLine($"  {i + 1}. {strategies[i].Name}");
        return strategies[_input.ReadInt("Choose: ", 1, strategies.Count) - 1];
    }

    // ---- Output helpers ---------------------------------------------------------------------

    private void PrintPlayerTable(IReadOnlyList<Player> players)
    {
        if (players.Count == 0)
        {
            _out.WriteLine("No players to show.");
            return;
        }
        _out.WriteLine($"{"Short ID",-9} {"Username",-20} {"Type",-7} {"Best",9} {"Hours",7} {"Sess.",5} {"Points",7}");
        _out.WriteLine(new string('-', 70));
        foreach (Player p in players)
            _out.WriteLine($"{p.ShortId,-9} {p.Username,-20} {p.Kind,-7} {p.BestScore,9} {p.TotalHours,7:0.##} {p.TotalSessions,5} {p.RankingPoints,7}");
    }

    private void PrintPlayerDetails(Player player)
    {
        _out.WriteLine(player.Describe());
        if (player.Stats.Count == 0)
        {
            _out.WriteLine("  No games played yet.");
            return;
        }
        foreach (GameStats s in player.Stats)
        {
            _out.WriteLine($"  {_games.TitleOf(s.GameId),-22} {s.HoursPlayed,6:0.##}h  {s.SessionsPlayed,3} session(s)  " +
                           $"high score {s.HighScore,9}  last played {s.LastPlayed:dd MMM yyyy}");
        }
    }

    private void PrintRanked(IReadOnlyList<Player> players, Func<Player, string> detail)
    {
        if (players.Count == 0)
        {
            _out.WriteLine("  (no data yet)");
            return;
        }
        for (int i = 0; i < players.Count; i++)
            _out.WriteLine($"  {i + 1,2}. {players[i].Username,-20} {detail(players[i])}");
    }
}
