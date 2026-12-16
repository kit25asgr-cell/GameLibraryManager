using System.Diagnostics;
using GameLibrary.Interfaces;
using GameLibrary.Models;

namespace GameLibrary.Algorithms;

/// <summary>Timing of one algorithm in the comparison.</summary>
public sealed record SortTiming(string Algorithm, double Milliseconds, bool MatchesBuiltIn);

/// <summary>
/// Compares the manual sorts with the built-in List.Sort on the real players.
/// The player list is repeated until it reaches <c>targetSize</c> items, because
/// a handful of players sort too fast to measure.
/// </summary>
public static class SortBenchmark
{
    public static IReadOnlyList<SortTiming> Run(IReadOnlyList<Player> players, IPlayerSortStrategy strategy, int targetSize)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(strategy);
        if (players.Count == 0)
            return Array.Empty<SortTiming>();

        var data = new List<Player>(targetSize);
        var random = new Random(42); // fixed seed: the same shuffled data every run
        while (data.Count < targetSize)
            data.Add(players[random.Next(players.Count)]);

        var builtIn = new List<Player>(data);
        double builtInMs = Time(() => builtIn.Sort(strategy.Compare));

        var quick = new List<Player>(data);
        double quickMs = Time(() => SortingAlgorithms.QuickSort(quick, strategy.Compare));

        var insertion = new List<Player>(data);
        double insertionMs = Time(() => SortingAlgorithms.InsertionSort(insertion, strategy.Compare));

        return new[]
        {
            new SortTiming("Quick sort (manual)", quickMs, SameOrder(quick, builtIn, strategy)),
            new SortTiming("Insertion sort (manual)", insertionMs, SameOrder(insertion, builtIn, strategy)),
            new SortTiming("List.Sort (built-in)", builtInMs, true)
        };
    }

    private static double Time(Action action)
    {
        var stopwatch = Stopwatch.StartNew();
        action();
        stopwatch.Stop();
        return stopwatch.Elapsed.TotalMilliseconds;
    }

    // Compare with the strategy rather than by reference: the list contains repeated players.
    private static bool SameOrder(List<Player> a, List<Player> b, IPlayerSortStrategy strategy)
    {
        for (int i = 0; i < a.Count; i++)
        {
            if (strategy.Compare(a[i], b[i]) != 0)
                return false;
        }
        return true;
    }
}
