using GameLibrary.Algorithms;

namespace GameLibrary.Tests;

public class AlgorithmTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(13, 6)]
    [InlineData(7, 3)]
    [InlineData(8, -1)]
    [InlineData(0, -1)]
    [InlineData(99, -1)]
    public void BinarySearch_ReturnsIndexOrMinusOne(int key, int expectedIndex)
    {
        int[] sorted = { 1, 3, 5, 7, 9, 11, 13 };

        int index = SearchAlgorithms.BinarySearch(sorted, key, x => x);

        Assert.Equal(expectedIndex, index);
    }

    [Fact]
    public void BinarySearch_OnThousandItems_NeedsAtMostTenComparisons()
    {
        int[] sorted = Enumerable.Range(1, 1000).ToArray();

        SearchAlgorithms.BinarySearch(sorted, 777, x => x, Comparer<int>.Default, out int comparisons);

        Assert.InRange(comparisons, 1, 10); // log2(1000) is about 10
    }

    [Fact]
    public void BinarySearchPrefix_FindsTheWholeBlockSharingThePrefix()
    {
        string[] sortedKeys = { "0a1", "3f20", "3f2a", "3f2a9", "3f2b", "ffff" };

        List<string> matches = SearchAlgorithms.BinarySearchPrefix(sortedKeys, "3f2a", k => k, out int comparisons);

        Assert.Equal(new[] { "3f2a", "3f2a9" }, matches);
        Assert.InRange(comparisons, 1, 3);
        Assert.Empty(SearchAlgorithms.BinarySearchPrefix(sortedKeys, "zz", k => k, out _));
        Assert.Equal(sortedKeys, SearchAlgorithms.BinarySearchPrefix(sortedKeys, "", k => k, out _));
    }

    [Fact]
    public void LinearSearch_ReturnsAllMatchesInOriginalOrder()
    {
        var words = new[] { "apple", "banana", "avocado", "cherry" };

        List<string> result = SearchAlgorithms.LinearSearch(words, w => w.StartsWith('a'));

        Assert.Equal(new[] { "apple", "avocado" }, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(50)]
    [InlineData(1000)]
    public void QuickSort_MatchesBuiltInSort(int size)
    {
        var random = new Random(size);
        List<int> data = Enumerable.Range(0, size).Select(_ => random.Next(-500, 500)).ToList();
        List<int> expected = data.OrderBy(x => x).ToList();

        SortingAlgorithms.QuickSort(data, (a, b) => a.CompareTo(b));

        Assert.Equal(expected, data);
    }

    [Fact]
    public void QuickSort_AlreadySortedAndReversedInput_SortsCorrectly()
    {
        List<int> ascending = Enumerable.Range(0, 5000).ToList();
        List<int> descending = Enumerable.Range(0, 5000).Reverse().ToList();

        SortingAlgorithms.QuickSort(ascending, (a, b) => a.CompareTo(b));
        SortingAlgorithms.QuickSort(descending, (a, b) => a.CompareTo(b));

        Assert.Equal(Enumerable.Range(0, 5000), ascending);
        Assert.Equal(Enumerable.Range(0, 5000), descending);
    }

    [Fact]
    public void InsertionSort_SortsDescendingWithCustomComparison()
    {
        var data = new List<int> { 4, 1, 9, 4, 7 };

        SortingAlgorithms.InsertionSort(data, (a, b) => b.CompareTo(a));

        Assert.Equal(new[] { 9, 7, 4, 4, 1 }, data);
    }
}
