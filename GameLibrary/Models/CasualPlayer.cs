namespace GameLibrary.Models;

/// <summary>A regular player. Optionally records a favourite genre. Uses the standard ranking points.</summary>
public sealed class CasualPlayer : Player
{
    public CasualPlayer(Guid id, Username username, DateTime joinedOn, Genre? favouriteGenre = null)
        : base(id, username, joinedOn)
    {
        FavouriteGenre = favouriteGenre;
    }

    public Genre? FavouriteGenre { get; }

    public override PlayerKind Kind => PlayerKind.Casual;

    public override string Describe() =>
        base.Describe() + (FavouriteGenre is null ? string.Empty : $", favourite genre {FavouriteGenre}");
}
