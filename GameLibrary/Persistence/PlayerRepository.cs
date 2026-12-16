using GameLibrary.Exceptions;
using GameLibrary.Factories;
using GameLibrary.Models;

namespace GameLibrary.Persistence;

/// <summary>Stores players (both kinds) in players.json.</summary>
public sealed class PlayerRepository : JsonRepository<Player, PlayerDto>
{
    private readonly PlayerFactory _factory;

    public PlayerRepository(JsonFileStore store, string filePath, PlayerFactory factory)
        : base(store, filePath)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    protected override PlayerDto ToDto(Player player)
    {
        var dto = new PlayerDto
        {
            Id = player.Id,
            Kind = player.Kind,
            Username = player.Username.Value,
            JoinedOn = player.JoinedOn,
            Stats = player.Stats.Select(s => new GameStatsDto
            {
                GameId = s.GameId,
                HoursPlayed = s.HoursPlayed,
                HighScore = s.HighScore,
                SessionsPlayed = s.SessionsPlayed,
                LastPlayed = s.LastPlayed
            }).ToList()
        };

        // Pattern matching on the subclass to save its extra fields.
        switch (player)
        {
            case ProPlayer pro:
                dto.TeamName = pro.TeamName;
                dto.TournamentWins = pro.TournamentWins;
                break;
            case CasualPlayer casual:
                dto.FavouriteGenre = casual.FavouriteGenre;
                break;
        }
        return dto;
    }

    protected override Player FromDto(PlayerDto dto)
    {
        var details = new PlayerDetails(dto.Kind, dto.Username, dto.TeamName, dto.FavouriteGenre, dto.TournamentWins);
        Player player = _factory.Create(dto.Id, dto.JoinedOn, details);
        player.RestoreStats((dto.Stats ?? new List<GameStatsDto>()).Select(s =>
            GameStats.Restore(s.GameId, s.HoursPlayed, s.HighScore, s.SessionsPlayed, s.LastPlayed)));
        return player;
    }

    // Usernames must stay unique even if someone edits the file by hand.
    protected override void CheckCanLoad(Player player, IReadOnlyList<Player> alreadyLoaded)
    {
        if (alreadyLoaded.Any(p => p.Username == player.Username))
            throw new DuplicateEntityException($"the username '{player.Username}' appears twice");
    }
}
