using GameLibrary.Models;

namespace GameLibrary.Persistence;

/// <summary>
/// The shape of every data file: a version number and save time around the records.
/// The version lets a future release recognise old files and convert them, and stops this
/// version from silently overwriting a file written by a newer one.
/// </summary>
public sealed class DataFileEnvelope<T>
{
    public int SchemaVersion { get; set; }
    public DateTime SavedAtUtc { get; set; }
    public int RecordCount { get; set; }
    public List<T>? Items { get; set; }
}

// Data transfer objects: plain classes with public get/set, shaped exactly like the JSON.
// The model classes keep private setters and validation; the repositories copy between the two.

public sealed class PlayerDto
{
    public Guid Id { get; set; }
    public PlayerKind Kind { get; set; }
    public string Username { get; set; } = string.Empty;
    public DateTime JoinedOn { get; set; }
    public string? TeamName { get; set; }
    public int TournamentWins { get; set; }
    public Genre? FavouriteGenre { get; set; }
    public List<GameStatsDto>? Stats { get; set; } = new();
}

public sealed class GameStatsDto
{
    public Guid GameId { get; set; }
    public double HoursPlayed { get; set; }
    public int HighScore { get; set; }
    public int SessionsPlayed { get; set; }
    public DateTime? LastPlayed { get; set; }
}

public sealed class GameDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public Genre Genre { get; set; }
    public int ReleaseYear { get; set; }
}
