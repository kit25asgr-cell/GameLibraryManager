using GameLibrary.Exceptions;
using GameLibrary.Models;

namespace GameLibrary.Persistence;

/// <summary>Stores the game library in games.json.</summary>
public sealed class GameRepository : JsonRepository<Game, GameDto>
{
    public GameRepository(JsonFileStore store, string filePath) : base(store, filePath) { }

    protected override GameDto ToDto(Game game) => new()
    {
        Id = game.Id,
        Title = game.Title,
        Genre = game.Genre,
        ReleaseYear = game.ReleaseYear
    };

    protected override Game FromDto(GameDto dto) => new(dto.Id, dto.Title, dto.Genre, dto.ReleaseYear);

    protected override void CheckCanLoad(Game game, IReadOnlyList<Game> alreadyLoaded)
    {
        if (alreadyLoaded.Any(g => g.Title.Equals(game.Title, StringComparison.OrdinalIgnoreCase)))
            throw new DuplicateEntityException($"the title '{game.Title}' appears twice");
    }
}
