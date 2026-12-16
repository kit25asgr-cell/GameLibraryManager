using GameLibrary.Exceptions;

namespace GameLibrary.Models;

/// <summary>A game in the studio's library. Immutable once created.</summary>
public sealed class Game : Entity
{
    public const int FirstReleaseYear = 1970;
    public const int MaxTitleLength = 60;

    public Game(Guid id, string title, Genre genre, int releaseYear) : base(id)
    {
        string trimmed = (title ?? string.Empty).Trim();
        if (trimmed.Length == 0)
            throw new ValidationException("Game title is required.");
        if (trimmed.Length > MaxTitleLength || trimmed.Any(char.IsControl))
            throw new ValidationException($"Game title must be at most {MaxTitleLength} normal characters.");
        if (!Enum.IsDefined(genre))
            throw new ValidationException($"Unknown genre '{genre}'.");
        int latestYear = DateTime.Now.Year + 1;
        if (releaseYear < FirstReleaseYear || releaseYear > latestYear)
            throw new ValidationException($"Release year must be between {FirstReleaseYear} and {latestYear}.");

        Title = trimmed;
        Genre = genre;
        ReleaseYear = releaseYear;
    }

    public string Title { get; }
    public Genre Genre { get; }
    public int ReleaseYear { get; }

    public override string ToString() => $"{Title} ({Genre}, {ReleaseYear})";
}
