using GameLibrary.Exceptions;
using GameLibrary.Models;

namespace GameLibrary.Factories;

/// <summary>Everything needed to create a player of any kind.</summary>
public sealed record PlayerDetails(
    PlayerKind Kind,
    string Username,
    string? TeamName = null,
    Genre? FavouriteGenre = null,
    int TournamentWins = 0);

/// <summary>
/// Factory pattern: the one place that knows which subclass to create for each
/// <see cref="PlayerKind"/>. Both the service (new players) and the repository
/// (players loaded from JSON) use it, so adding a new kind means changing only this class.
/// </summary>
public sealed class PlayerFactory
{
    /// <summary>A brand-new player with a fresh, collision-free ID.</summary>
    public Player CreateNew(DateTime joinedOn, PlayerDetails details) => Create(Guid.NewGuid(), joinedOn, details);

    /// <summary>A player with a known ID (used when loading saved data).</summary>
    public Player Create(Guid id, DateTime joinedOn, PlayerDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        Username username = Username.Create(details.Username);

        return details.Kind switch
        {
            PlayerKind.Casual => new CasualPlayer(id, username, joinedOn, details.FavouriteGenre),
            PlayerKind.Pro => new ProPlayer(id, username, joinedOn, details.TeamName ?? string.Empty, details.TournamentWins),
            _ => throw new ValidationException($"Unknown player type '{details.Kind}'.")
        };
    }
}
