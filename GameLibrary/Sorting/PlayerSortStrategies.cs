using GameLibrary.Interfaces;
using GameLibrary.Models;

namespace GameLibrary.Sorting;

// Strategy pattern: each class below is one way of ordering players.
// Quick sort is not stable, so every strategy breaks ties by ID to give the same order every time.

public sealed class ByJoinedDateStrategy : IPlayerSortStrategy
{
    public string Name => "Date joined (oldest first)";
    public int Compare(Player x, Player y)
    {
        int result = x.JoinedOn.CompareTo(y.JoinedOn);
        return result != 0 ? result : x.Id.CompareTo(y.Id);
    }
}

public sealed class ByUsernameStrategy : IPlayerSortStrategy
{
    public string Name => "Username (A-Z)";
    public int Compare(Player x, Player y)
    {
        int result = string.Compare(x.Username.Value, y.Username.Value, StringComparison.OrdinalIgnoreCase);
        return result != 0 ? result : x.Id.CompareTo(y.Id);
    }
}

public sealed class ByHighScoreStrategy : IPlayerSortStrategy
{
    public string Name => "Best score (highest first)";
    public int Compare(Player x, Player y)
    {
        int result = y.BestScore.CompareTo(x.BestScore);
        return result != 0 ? result : x.Id.CompareTo(y.Id);
    }
}

public sealed class ByHoursPlayedStrategy : IPlayerSortStrategy
{
    public string Name => "Hours played (most active first)";
    public int Compare(Player x, Player y)
    {
        int result = y.TotalHours.CompareTo(x.TotalHours);
        return result != 0 ? result : x.Id.CompareTo(y.Id);
    }
}

public sealed class ByRankingPointsStrategy : IPlayerSortStrategy
{
    public string Name => "Ranking points (highest first)";
    public int Compare(Player x, Player y)
    {
        int result = y.RankingPoints.CompareTo(x.RankingPoints);
        return result != 0 ? result : x.Id.CompareTo(y.Id);
    }
}

/// <summary>All strategies, in the order the menu shows them.</summary>
public static class PlayerSortStrategies
{
    public static IReadOnlyList<IPlayerSortStrategy> All { get; } = new IPlayerSortStrategy[]
    {
        new ByUsernameStrategy(),
        new ByHighScoreStrategy(),
        new ByHoursPlayedStrategy(),
        new ByRankingPointsStrategy(),
        new ByJoinedDateStrategy()
    };
}
