using GameLibrary.Exceptions;

namespace GameLibrary.Models;

/// <summary>
/// A competitive player who belongs to a team and can win tournaments.
/// Overrides <see cref="RankingPoints"/>: 1.5x the standard points plus 50 per tournament win.
/// </summary>
public sealed class ProPlayer : Player
{
    public const int PointsPerTournamentWin = 50;
    public const double ProMultiplier = 1.5;
    public const int MaxTeamNameLength = 30;

    public ProPlayer(Guid id, Username username, DateTime joinedOn, string teamName, int tournamentWins = 0)
        : base(id, username, joinedOn)
    {
        string team = (teamName ?? string.Empty).Trim();
        if (team.Length == 0 || team.Length > MaxTeamNameLength || team.Any(char.IsControl))
            throw new ValidationException($"Pro players need a team name of 1-{MaxTeamNameLength} characters.");
        if (tournamentWins < 0)
            throw new ValidationException("Tournament wins cannot be negative.");

        TeamName = team;
        TournamentWins = tournamentWins;
    }

    public string TeamName { get; }
    public int TournamentWins { get; private set; }

    public override PlayerKind Kind => PlayerKind.Pro;

    public override int RankingPoints =>
        (int)Math.Round(base.RankingPoints * ProMultiplier) + TournamentWins * PointsPerTournamentWin;

    public void AddTournamentWin() => TournamentWins++;

    public override string Describe() =>
        base.Describe() + $", team {TeamName}, {TournamentWins} tournament win(s)";
}
