using GameLibrary.Factories;
using GameLibrary.Models;
using GameLibrary.Services;

namespace GameLibrary;

/// <summary>Demo data offered on the first run, so every feature can be shown straight away.</summary>
public static class SampleData
{
    public static void Seed(PlayerService players, GameService games)
    {
        Game skyRacer = games.AddGame("Sky Racer", Genre.Racing, 2021);
        Game dungeon = games.AddGame("Dungeon Depths", Genre.RPG, 2019);
        Game blocks = games.AddGame("Block Puzzle Pro", Genre.Puzzle, 2023);
        Game arena = games.AddGame("Arena Legends", Genre.Shooter, 2022);
        Game kingdom = games.AddGame("Kingdom Builder", Genre.Strategy, 2020);
        games.AddGame("Goal Rush", Genre.Sports, 2024);

        Player nova = players.RegisterPlayer(new PlayerDetails(PlayerKind.Pro, "NovaStrike", TeamName: "Red Comets", TournamentWins: 2));
        Player pixel = players.RegisterPlayer(new PlayerDetails(PlayerKind.Casual, "PixelPanda", FavouriteGenre: Genre.Puzzle));
        Player ghost = players.RegisterPlayer(new PlayerDetails(PlayerKind.Pro, "Ghost_Byte", TeamName: "Night Owls"));
        Player luna = players.RegisterPlayer(new PlayerDetails(PlayerKind.Casual, "LunaQuest", FavouriteGenre: Genre.RPG));
        Player turbo = players.RegisterPlayer(new PlayerDetails(PlayerKind.Casual, "TurboTom"));
        Player zara = players.RegisterPlayer(new PlayerDetails(PlayerKind.Pro, "ZaraBlade", TeamName: "Red Comets", TournamentWins: 1));
        players.RegisterPlayer(new PlayerDetails(PlayerKind.Casual, "NewbieNed"));

        players.RecordSession(nova.Id, arena.Id, 3.5, 18400);
        players.RecordSession(nova.Id, arena.Id, 2.0, 21250);
        players.RecordSession(nova.Id, skyRacer.Id, 1.5, 9800);
        players.RecordSession(pixel.Id, blocks.Id, 4.0, 15600);
        players.RecordSession(pixel.Id, blocks.Id, 2.5, 14900);
        players.RecordSession(ghost.Id, arena.Id, 6.0, 19900);
        players.RecordSession(ghost.Id, kingdom.Id, 3.0, 7200);
        players.RecordSession(luna.Id, dungeon.Id, 8.0, 12300);
        players.RecordSession(luna.Id, dungeon.Id, 5.5, 13750);
        players.RecordSession(turbo.Id, skyRacer.Id, 1.0, 11200);
        players.RecordSession(zara.Id, skyRacer.Id, 2.5, 16800);
        players.RecordSession(zara.Id, arena.Id, 4.0, 20500);
    }
}
