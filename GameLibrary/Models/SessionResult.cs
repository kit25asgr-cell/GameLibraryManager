namespace GameLibrary.Models;

/// <summary>What happened when a gameplay session was recorded.</summary>
public sealed record SessionResult(Player Player, Game Game, GameStats Stats, bool IsNewHighScore, int PreviousHighScore);
