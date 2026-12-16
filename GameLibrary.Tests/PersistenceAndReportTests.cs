using GameLibrary.Exceptions;
using GameLibrary.Factories;
using GameLibrary.Interfaces;
using GameLibrary.Logging;
using GameLibrary.Models;
using GameLibrary.Persistence;
using GameLibrary.Reports;

namespace GameLibrary.Tests;

public class PersistenceAndReportTests
{
    private static JsonFileStore NewStore() =>
        new(new ListLogger(), new FixedClock(TestContext.Now)) { RetryDelay = TimeSpan.Zero };

    private static Game NewGame(string title = "Sky Racer") => new(Guid.NewGuid(), title, Genre.Racing, 2021);

    [Fact]
    public void PlayerRepository_SaveThenLoad_KeepsGuidIdsSubclassesAndStats()
    {
        using var temp = new TempFolder();
        var store = NewStore();
        var factory = new PlayerFactory();
        Game game = NewGame();

        var repo = new PlayerRepository(store, temp.File("players.json"), factory);
        var pro = new ProPlayer(Guid.NewGuid(), Username.Create("ProOne"), TestContext.Now, "Red Comets", 3);
        pro.RecordSession(game, 2.5, 4200, TestContext.Now);
        var casual = new CasualPlayer(Guid.NewGuid(), Username.Create("Casual1"), TestContext.Now, Genre.Puzzle);
        repo.Add(pro);
        repo.Add(casual);
        repo.SaveChanges();

        var reloaded = new PlayerRepository(store, temp.File("players.json"), factory);
        reloaded.Load();

        var loadedPro = Assert.IsType<ProPlayer>(reloaded.GetById(pro.Id));
        Assert.Equal("Red Comets", loadedPro.TeamName);
        Assert.Equal(3, loadedPro.TournamentWins);
        Assert.Equal(4200, loadedPro.GetStatsFor(game.Id)!.HighScore);
        Assert.Equal(Genre.Puzzle, Assert.IsType<CasualPlayer>(reloaded.GetById(casual.Id)).FavouriteGenre);
    }

    [Fact]
    public void Save_KeepsPreviousVersionAsBackup_AndLeavesNoTempFile()
    {
        using var temp = new TempFolder();
        string path = temp.File("games.json");
        var repo = new GameRepository(NewStore(), path);

        repo.Add(NewGame("First"));
        repo.SaveChanges();
        repo.Add(NewGame("Second"));
        repo.SaveChanges();

        Assert.True(File.Exists(JsonFileStore.BackupPath(path)));
        Assert.Contains("First", File.ReadAllText(JsonFileStore.BackupPath(path)));
        Assert.DoesNotContain("Second", File.ReadAllText(JsonFileStore.BackupPath(path)));
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Save_WhenDiskWriteFails_ThrowsDataFileException_AndRetriesSuccessfullyLater()
    {
        using var temp = new TempFolder();
        string path = temp.File("games.json");
        Directory.CreateDirectory(path); // a folder where the file should be: every write attempt fails
        var repo = new GameRepository(NewStore(), path);
        repo.Add(NewGame());

        Assert.Throws<DataFileException>(() => repo.SaveChanges());
        Assert.True(repo.HasUnsavedChanges);

        Directory.Delete(path);  // the problem goes away...
        repo.SaveChanges();      // ...and the retry saves the change that was kept in memory
        Assert.False(repo.HasUnsavedChanges);
        Assert.Contains("Sky Racer", File.ReadAllText(path));
    }

    [Fact]
    public void Load_MissingFile_StartsEmptyWithoutError()
    {
        using var temp = new TempFolder();
        var repo = new GameRepository(NewStore(), temp.File("missing.json"));

        repo.Load();

        Assert.Equal(0, repo.Count);
    }

    [Fact]
    public void Load_DamagedFile_RestoresFromBackup_AndKeepsDamagedCopy()
    {
        using var temp = new TempFolder();
        string path = temp.File("games.json");
        var repo = new GameRepository(NewStore(), path);
        repo.Add(NewGame("Kept Game"));
        repo.SaveChanges();
        repo.SaveChanges(); // second save creates the .bak
        File.WriteAllText(path, "{ this is not valid json ]");

        var store = NewStore();
        var reloaded = new GameRepository(store, path);
        reloaded.Load();

        Assert.Equal("Kept Game", reloaded.GetAll().Single().Title);
        Assert.Contains("backup was loaded", store.Warnings.Single());
        Assert.Single(Directory.GetFiles(temp.Path, "games.json.corrupt-*"));
        Assert.Contains("Kept Game", File.ReadAllText(path)); // main file repaired from the backup
    }

    [Fact]
    public void Load_DamagedFileWithoutBackup_StartsEmptyAndWarns()
    {
        using var temp = new TempFolder();
        string path = temp.File("games.json");
        File.WriteAllText(path, "[ \"old format or garbage\" ]");
        var store = NewStore();
        var repo = new GameRepository(store, path);

        repo.Load();

        Assert.Equal(0, repo.Count);
        Assert.Contains("no usable backup", store.Warnings.Single());
    }

    [Fact]
    public void Load_RecordCountMismatch_IsTreatedAsDamaged()
    {
        using var temp = new TempFolder();
        string path = temp.File("games.json");
        File.WriteAllText(path, """{ "SchemaVersion": 1, "RecordCount": 5, "Items": [] }""");
        var store = NewStore();

        new GameRepository(store, path).Load();

        Assert.Contains("should contain 5 records", store.Warnings.Single());
    }

    [Fact]
    public void Load_FileFromNewerVersion_IsRefusedAndLeftUntouched()
    {
        using var temp = new TempFolder();
        string path = temp.File("games.json");
        const string futureFile = """{ "SchemaVersion": 99, "RecordCount": 0, "Items": [] }""";
        File.WriteAllText(path, futureFile);

        var repo = new GameRepository(NewStore(), path);

        Assert.Throws<DataFileException>(() => repo.Load());
        Assert.Equal(futureFile, File.ReadAllText(path));
    }

    [Fact]
    public void Load_InvalidOrDuplicateRecords_AreSkippedAndOthersKept()
    {
        using var temp = new TempFolder();
        string path = temp.File("games.json");
        File.WriteAllText(path, $$"""
            { "SchemaVersion": 1, "RecordCount": 4, "Items": [
              { "Id": "{{Guid.NewGuid()}}", "Title": "Good Game", "Genre": "Puzzle", "ReleaseYear": 2020 },
              { "Id": "{{Guid.NewGuid()}}", "Title": "",          "Genre": "Puzzle", "ReleaseYear": 2020 },
              { "Id": "{{Guid.Empty}}",     "Title": "No Id",     "Genre": "Puzzle", "ReleaseYear": 2020 },
              { "Id": "{{Guid.NewGuid()}}", "Title": "good game", "Genre": "Puzzle", "ReleaseYear": 2020 }
            ] }
            """);
        var store = NewStore();
        var repo = new GameRepository(store, path);

        repo.Load();

        Assert.Equal("Good Game", repo.GetAll().Single().Title);
        Assert.Equal(3, store.Warnings.Count);
    }

    [Fact]
    public void SingleInstanceLock_SecondCopyIsRefused_UntilFirstIsReleased()
    {
        using var temp = new TempFolder();
        string lockPath = temp.File(".lock");

        using (SingleInstanceLock.Acquire(lockPath))
        {
            Assert.Throws<DataFolderLockedException>(() => SingleInstanceLock.Acquire(lockPath));
        }

        using (SingleInstanceLock.Acquire(lockPath)) { } // free again after release
    }

    [Fact]
    public void FileLogger_WritesOneTimestampedLinePerEntry()
    {
        using var temp = new TempFolder();
        var logger = new FileLogger(temp.File("log.txt"), new FixedClock(TestContext.Now));

        logger.Info("first");
        logger.Error("second\nline");

        string[] lines = File.ReadAllLines(temp.File("log.txt"));
        Assert.Equal(2, lines.Length);
        Assert.Equal("2026-12-01 10:00:00 [INFO] first", lines[0]);
        Assert.EndsWith("[ERROR] second line", lines[1]);
    }

    [Fact]
    public void ReportService_BuildLeaderboard_AndExportBothFormats()
    {
        using var temp = new TempFolder();
        var ctx = new TestContext();
        Game game = ctx.AddGame();
        Player idle = ctx.AddCasual("IdlePlayer");
        Player a = ctx.AddCasual("Alice");
        Player b = ctx.AddPro("BobPro");
        ctx.PlayerService.RecordSession(a.Id, game.Id, 5, 100);
        ctx.PlayerService.RecordSession(b.Id, game.Id, 1, 900);
        var service = new ReportService(ctx.PlayerService, ctx.GameService, new ListLogger());

        LeaderboardReport report = service.BuildLeaderboard(topCount: 5);
        List<string> files = service.Export(report, new IReportWriter[] { new TxtReportWriter(), new CsvReportWriter() }, temp.Path);

        Assert.Equal(new[] { "BobPro", "Alice" }, report.TopScorers.Select(p => p.Username.Value));
        Assert.Equal(new[] { "Alice", "BobPro" }, report.MostActive.Select(p => p.Username.Value));
        Assert.DoesNotContain(idle, report.TopScorers); // players with no sessions are left out
        Assert.Equal(2, files.Count);
        string[] csv = File.ReadAllLines(files.Single(f => f.EndsWith(".csv")));
        Assert.Equal(1 + 3, csv.Length); // header + every player
    }

    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    public void CsvEscape_QuotesFieldsWithSpecialCharacters(string input, string expected)
    {
        Assert.Equal(expected, CsvReportWriter.Escape(input));
    }
}
