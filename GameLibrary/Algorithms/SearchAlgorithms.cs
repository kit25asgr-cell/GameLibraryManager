namespace GameLibrary.Algorithms;

/// <summary>
/// Hand-written search algorithms used on the real player and game data.
/// <list type="bullet">
/// <item>Linear search: checks every item. O(n). Works on any list and any condition,
/// so it is used for "username contains ...".</item>
/// <item>Binary search: halves the search range each step. O(log n). Needs a list sorted
/// by the key, so it is used to find players and games by ID (the repository keeps them sorted).</item>
/// <item>Binary prefix search: finds where a prefix would start (a "lower bound"), then
/// collects the neighbours that share the prefix. Used for short IDs like "3f2a9c1e".</item>
/// </list>
/// </summary>
public static class SearchAlgorithms
{
    /// <summary>Returns every item that matches, in the original order.</summary>
    public static List<T> LinearSearch<T>(IEnumerable<T> items, Func<T, bool> isMatch)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(isMatch);

        var matches = new List<T>();
        foreach (T item in items)
        {
            if (isMatch(item))
                matches.Add(item);
        }
        return matches;
    }

    /// <summary>Returns the index of the item whose key equals <paramref name="key"/>, or -1.</summary>
    public static int BinarySearch<T, TKey>(IReadOnlyList<T> sortedItems, TKey key, Func<T, TKey> keySelector)
        => BinarySearch(sortedItems, key, keySelector, Comparer<TKey>.Default, out _);

    /// <summary>Binary search with an explicit comparer (e.g. ordinal string comparison).</summary>
    public static int BinarySearch<T, TKey>(IReadOnlyList<T> sortedItems, TKey key, Func<T, TKey> keySelector, IComparer<TKey> comparer)
        => BinarySearch(sortedItems, key, keySelector, comparer, out _);

    /// <summary>Binary search that also reports how many items were compared (shown in the menu).</summary>
    public static int BinarySearch<T, TKey>(
        IReadOnlyList<T> sortedItems, TKey key, Func<T, TKey> keySelector, IComparer<TKey> comparer, out int comparisons)
    {
        ArgumentNullException.ThrowIfNull(sortedItems);
        ArgumentNullException.ThrowIfNull(keySelector);
        ArgumentNullException.ThrowIfNull(comparer);

        comparisons = 0;
        int low = 0;
        int high = sortedItems.Count - 1;

        while (low <= high)
        {
            int mid = low + (high - low) / 2; // avoids overflow of (low + high)
            comparisons++;
            int result = comparer.Compare(keySelector(sortedItems[mid]), key);

            if (result == 0)
                return mid;
            if (result < 0)
                low = mid + 1;  // key is in the right half
            else
                high = mid - 1; // key is in the left half
        }
        return -1;
    }

    /// <summary>
    /// All items whose key starts with <paramref name="prefix"/>, in a list sorted by key
    /// (ordinal). Every key with the prefix sits in one block, starting at the first key that
    /// is not smaller than the prefix, so binary search finds the block in O(log n).
    /// </summary>
    public static List<T> BinarySearchPrefix<T>(
        IReadOnlyList<T> sortedItems, string prefix, Func<T, string> keySelector, out int comparisons)
    {
        ArgumentNullException.ThrowIfNull(sortedItems);
        ArgumentNullException.ThrowIfNull(prefix);
        ArgumentNullException.ThrowIfNull(keySelector);

        comparisons = 0;
        int low = 0;
        int high = sortedItems.Count; // exclusive: the answer may be "after the last item"

        while (low < high)
        {
            int mid = low + (high - low) / 2;
            comparisons++;
            if (string.CompareOrdinal(keySelector(sortedItems[mid]), prefix) < 0)
                low = mid + 1;
            else
                high = mid;
        }

        var matches = new List<T>();
        for (int i = low; i < sortedItems.Count && keySelector(sortedItems[i]).StartsWith(prefix, StringComparison.Ordinal); i++)
            matches.Add(sortedItems[i]);
        return matches;

    }
}
