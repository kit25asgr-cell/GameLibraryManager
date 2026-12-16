using GameLibrary.Models;

namespace GameLibrary.Interfaces;

/// <summary>
/// Strategy pattern: one way of ordering players. The sorting algorithm stays the same;
/// only the comparison changes, so a new ordering is a new small class, not a new sort.
/// </summary>
public interface IPlayerSortStrategy
{
    string Name { get; }

    /// <summary>Negative if x comes first, positive if y comes first, 0 if equal.</summary>
    int Compare(Player x, Player y);
}
