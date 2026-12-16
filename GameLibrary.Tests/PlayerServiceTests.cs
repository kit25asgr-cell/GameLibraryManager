using GameLibrary.Exceptions;
using GameLibrary.Models;
using GameLibrary.Services;
using GameLibrary.Sorting;

namespace GameLibrary.Tests;

public class PlayerServiceTests
{
    [Fact]
    public void RegisterPlayer_CreatesRightSubclass_AndSaves()
    {
        var ctx = new TestContext();

        Player first = ctx.AddCasual("Alice");
        Player second = ctx.AddPro("BobPro");

        Assert.NotEqual(first.Id, second.Id);
        Assert.IsType<ProPlayer>(second); // the factory picked the right subclass
        Assert.Equal(2, ctx.Players.SaveCount);
    }

    [Fact]
    public void DeleteThenRegister_NeverReusesAnId()
    {
        var ctx = new TestContext();
        Player first = ctx.AddCasual("Alice");
        ctx.PlayerService.DeletePlayer(first.Id);

        Player next = ctx.AddCasual("Bobby");

        // With "highest ID + 1" the new player would have taken the deleted player's ID.
        Assert.NotEqual(first.Id, next.Id);
    }

    [Fact]
    public void RegisterPlayer_DuplicateUsernameAnyCase_Throws()
    {
        var ctx = new TestContext();
        ctx.AddCasual("Alice");

        Assert.Throws<DuplicateEntityException>(() => ctx.AddCasual("  ALICE "));
        Assert.Equal(1, ctx.Players.Count);
    }

    [Fact]
    public void ResolvePlayer_AcceptsUsernameFullIdOrShortId()
    {
        var ctx = new TestContext();
        Player alice = ctx.AddWithId("3f2a9c1e-0000-0000-0000-000000000001", "Alice");
        ctx.AddWithId("7b11d204-0000-0000-0000-000000000002", "Bobby");

        Assert.Same(alice, ctx.PlayerService.ResolvePlayer("alice"));
        Assert.Same(alice, ctx.PlayerService.ResolvePlayer(alice.Id.ToString()));
        Assert.Same(alice, ctx.PlayerService.ResolvePlayer("3F2A"));
        Assert.Same(alice, ctx.PlayerService.ResolvePlayer(alice.ShortId));
    }

    [Fact]
    public void ResolvePlayer_AmbiguousShortId_AsksForMoreInsteadOfGuessing()
    {
        var ctx = new TestContext();
        ctx.AddWithId("abcd1111-0000-0000-0000-000000000001", "Alice");
        ctx.AddWithId("abcd2222-0000-0000-0000-000000000002", "Bobby");

        var ex = Assert.Throws<ValidationException>(() => ctx.PlayerService.ResolvePlayer("abcd"));
        Assert.Contains("matches 2 players", ex.Message);
        Assert.Equal("Bobby", ctx.PlayerService.ResolvePlayer("abcd2").Username.Value);
    }

    [Fact]
    public void ResolvePlayer_Unknown_ThrowsNotFound()
    {
        var ctx = new TestContext();
        ctx.AddCasual("Alice");

        Assert.Throws<EntityNotFoundException>(() => ctx.PlayerService.ResolvePlayer("nobody"));
        Assert.Throws<EntityNotFoundException>(() => ctx.PlayerService.GetPlayer(Guid.NewGuid()));
    }

    [Fact]
    public void SearchByUsername_FindsPartialMatchesIgnoringCase()
    {
        var ctx = new TestContext();
        ctx.AddCasual("PixelPanda");
        ctx.AddCasual("PixieDust");
        ctx.AddCasual("TurboTom");

        List<Player> results = ctx.PlayerService.SearchByUsername("pix");

        Assert.Equal(new[] { "PixelPanda", "PixieDust" }, results.Select(p => p.Username.Value).OrderBy(n => n));
    }

    [Fact]
    public void RecordSession_UnknownGame_ThrowsAndChangesNothing()
    {
        var ctx = new TestContext();
        Player player = ctx.AddCasual("Alice");
        int savesBefore = ctx.Players.SaveCount;

        Assert.Throws<EntityNotFoundException>(() => ctx.PlayerService.RecordSession(player.Id, Guid.NewGuid(), 1, 100));
        Assert.Empty(player.Stats);
        Assert.Equal(savesBefore, ctx.Players.SaveCount);
    }

    [Fact]
    public void RecordSession_NewHighScore_RaisesEventForObservers()
    {
        var ctx = new TestContext();
        Player player = ctx.AddCasual("Alice");
        Game game = ctx.AddGame();
        var events = new List<ActivityType>();
        ctx.PlayerService.ActivityOccurred += (_, e) => events.Add(e.Type);

        ctx.PlayerService.RecordSession(player.Id, game.Id, 1, 500);
        ctx.PlayerService.RecordSession(player.Id, game.Id, 1, 200);

        Assert.Equal(
            new[] { ActivityType.SessionRecorded, ActivityType.NewHighScore, ActivityType.SessionRecorded },
            events);
    }

    [Fact]
    public void FailedSave_IsReported_AndMarkedForRetry()
    {
        var ctx = new TestContext();
        Player player = ctx.AddCasual("Alice");
        Game game = ctx.AddGame();
        ctx.Players.FailNextSave = true;

        Assert.Throws<DataFileException>(() => ctx.PlayerService.RecordSession(player.Id, game.Id, 1, 100));

        Assert.True(ctx.Players.HasUnsavedChanges); // the app will retry on the next save or on exit
        ctx.Players.SaveChanges();
        Assert.False(ctx.Players.HasUnsavedChanges);
    }

    [Fact]
    public void RenamePlayer_ToNameTakenByAnotherPlayer_Throws_ButOwnCaseChangeIsAllowed()
    {
        var ctx = new TestContext();
        ctx.AddCasual("Alice");
        Player bob = ctx.AddCasual("Bobby");

        Assert.Throws<DuplicateEntityException>(() => ctx.PlayerService.RenamePlayer(bob.Id, "alice"));
        ctx.PlayerService.RenamePlayer(bob.Id, "BOBBY");
        Assert.Equal("BOBBY", bob.Username.Value);
    }

    [Fact]
    public void RecordTournamentWin_ForCasualPlayer_Throws()
    {
        var ctx = new TestContext();
        Player casual = ctx.AddCasual("Alice");

        Assert.Throws<ValidationException>(() => ctx.PlayerService.RecordTournamentWin(casual.Id));
    }

    [Fact]
    public void GetSortedPlayers_ByHighScore_OrdersHighestFirst()
    {
        var ctx = new TestContext();
        Game game = ctx.AddGame();
        foreach ((string name, int score) in new[] { ("Low", 100), ("High", 900), ("Middle", 300) })
        {
            Player p = ctx.AddCasual(name + "Player");
            ctx.PlayerService.RecordSession(p.Id, game.Id, 1, score);
        }

        List<Player> sorted = ctx.PlayerService.GetSortedPlayers(new ByHighScoreStrategy());

        Assert.Equal(new[] { 900, 300, 100 }, sorted.Select(p => p.BestScore));
    }

    [Fact]
    public void AddGame_RejectsDuplicateTitles()
    {
        var ctx = new TestContext();
        ctx.AddGame("Sky Racer");

        Assert.Throws<DuplicateEntityException>(() => ctx.AddGame("sky racer"));
        Assert.Equal(1, ctx.Games.Count);
    }
}
