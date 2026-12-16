namespace GameLibrary.Algorithms;

/// <summary>
/// Hand-written sorting algorithms. Both sort the list in place using a
/// <see cref="Comparison{T}"/>, so the same code sorts by score, hours, name, ...
/// <list type="bullet">
/// <item>Quick sort: average O(n log n). Picks the middle item as the pivot, moves smaller
/// items to its left and larger to its right, then sorts each side.</item>
/// <item>Insertion sort: O(n^2), but simple and fast for small or nearly sorted lists.
/// Kept for the comparison in the menu.</item>
/// </list>
/// </summary>
public static class SortingAlgorithms
{
    public static void QuickSort<T>(IList<T> items, Comparison<T> comparison)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(comparison);
        QuickSortRange(items, 0, items.Count - 1, comparison);
    }

    private static void QuickSortRange<T>(IList<T> items, int low, int high, Comparison<T> comparison)
    {
        // Recurse into the smaller side and loop on the larger side,
        // so the recursion depth stays O(log n) even on unlucky data.
        while (low < high)
        {
            int pivotIndex = Partition(items, low, high, comparison);
            if (pivotIndex - low < high - pivotIndex)
            {
                QuickSortRange(items, low, pivotIndex - 1, comparison);
                low = pivotIndex + 1;
            }
            else
            {
                QuickSortRange(items, pivotIndex + 1, high, comparison);
                high = pivotIndex - 1;
            }
        }
    }

    private static int Partition<T>(IList<T> items, int low, int high, Comparison<T> comparison)
    {
        // Middle element as pivot: already-sorted input does not become the O(n^2) worst case.
        int middle = low + (high - low) / 2;
        Swap(items, middle, high);
        T pivot = items[high];

        int storeIndex = low;
        for (int i = low; i < high; i++)
        {
            if (comparison(items[i], pivot) < 0)
            {
                Swap(items, i, storeIndex);
                storeIndex++;
            }
        }
        Swap(items, storeIndex, high); // pivot goes to its final position
        return storeIndex;
    }

    public static void InsertionSort<T>(IList<T> items, Comparison<T> comparison)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(comparison);

        for (int i = 1; i < items.Count; i++)
        {
            T current = items[i];
            int j = i - 1;
            while (j >= 0 && comparison(items[j], current) > 0)
            {
                items[j + 1] = items[j]; // shift larger items one place right
                j--;
            }
            items[j + 1] = current;
        }
    }

    private static void Swap<T>(IList<T> items, int a, int b)
    {
        if (a == b) return;
        (items[a], items[b]) = (items[b], items[a]);
    }
}
