using GameLibrary.Exceptions;
using GameLibrary.Factories;
using GameLibrary.Models;

namespace GameLibrary.Tests;

public class ModelTests
{
    private static readonly Game TestGame = new(Guid.NewGuid(), "Sky Racer", Genre.Racing, 2021);

    private static CasualPlayer NewCasual(string name = "Alice") =>
        new(Guid.NewGuid(), Username.Create(name), TestContext.Now);

    [Fact]
    public void RecordSession_AddsHoursAndSessions_AndSetsFirstHighScore()
    {
        var player = NewCasual();

        SessionResult result = player.RecordSession(TestGame, 2.5, 1000, TestContext.Now);

        Assert.True(result.IsNewHighScore);
        Assert.Equal(2.5, player.TotalHours);
        Assert.Equal(1, player.TotalSessions);
        Assert.Equal(1000, player.BestScore);
    }

    [Fact]
    public void RecordSession_LowerScore_KeepsPreviousHighScore()
    {
        var player = NewCasual();
        player.RecordSession(TestGame, 1, 5000, TestContext.Now);

        SessionResult result = player.RecordSession(TestGame, 1, 3000, TestContext.Now);

        Assert.False(result.IsNewHighScore);
        Assert.Equal(5000, player.BestScore);
        Assert.Equal(2, player.GetStatsFor(TestGame.Id)!.SessionsPlayed);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-1, 100)]
    [InlineData(25, 100)]
    [InlineData(double.NaN, 100)]
    [InlineData(2, -5)]
    [InlineData(2, 1_000_000_000)]
    public void RecordSession_InvalidHoursOrScore_ThrowsAndChangesNothing(double hours, int score)
    {
        var player = NewCasual();

        Assert.Throws<ValidationException>(() => player.RecordSession(TestGame, hours, score, TestContext.Now));
        Assert.Empty(player.Stats); // no empty stats entry left behind
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("has space")]
    [InlineData("this_name_is_far_too_long")]
    public void Username_Invalid_Throws(string username)
    {
        Assert.Throws<ValidationException>(() => Username.Create(username));
    }

    [Fact]
    public void Username_EqualityIgnoresCaseAndTrimsSpaces()
    {
        Assert.Equal(Username.Create("NovaStrike"), Username.Create("  novastrike "));
        Assert.True(Username.Create("Nova_1") == Username.Create("NOVA_1"));
        Assert.Equal(Username.Create("abc").GetHashCode(), Username.Create("ABC").GetHashCode());
    }

    [Fact]
    public void NewPlayers_GetUniqueNonEmptyGuidIds()
    {
        var factory = new PlayerFactory();
        var ids = Enumerable.Range(0, 1000)
            .Select(i => factory.CreateNew(TestContext.Now, new PlayerDetails(PlayerKind.Casual, $"Player{i}")).Id)
            .ToList();

        Assert.DoesNotContain(Guid.Empty, ids);
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Entity_EmptyGuid_IsRejected()
    {
        Assert.Throws<ValidationException>(() => new Game(Guid.Empty, "Sky Racer", Genre.Racing, 2021));
    }

    [Fact]
    public void RankingPoints_ProPlayerOverride_AddsMultiplierAndTournamentBonus()
    {
        Player casual = NewCasual("Casual1");
        Player pro = new ProPlayer(Guid.NewGuid(), Username.Create("ProOne"), TestContext.Now, "Team", tournamentWins: 2);
        casual.RecordSession(TestGame, 10, 5000, TestContext.Now); // 10h*10 + 5000/100 = 150
        pro.RecordSession(TestGame, 10, 5000, TestContext.Now);    // 150*1.5 + 2*50 = 325

        // Same call on the base type, different result: polymorphism.
        Assert.Equal(150, casual.RankingPoints);
        Assert.Equal(325, pro.RankingPoints);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData("A team name that is far too long to be accepted")]
    public void ProPlayer_InvalidTeamName_Throws(string team)
    {
        Assert.Throws<ValidationException>(() =>
            new ProPlayer(Guid.NewGuid(), Username.Create("ProOne"), TestContext.Now, team));
    }
}
