using Xunit;

namespace VisionCortex.Tests;

public sealed class DisjointSetTests
{
    [Fact]
    public void Forest_union_find_counts_sets_and_reports_item_indices()
    {
        Assert.Equal("Label(7)", Label.From((nuint)7).ToString());
        Assert.True(Label.From((nuint)2).CompareTo(Label.From((nuint)3)) < 0);
        var labels = new Forests<int>();
        labels.MakeSet(17);
        Assert.Equal(Label.From((nuint)0), labels.FindSet(17));

        var forest = new Forests<int>();
        for (var i = 1; i <= 10; i++) forest.MakeSet(i);
        foreach (var (a,b) in new[] { (2,4), (5,7), (1,3), (8,9), (1,2), (5,6), (2,3) }) forest.Union(a,b);
        Assert.Equal(forest.FindSet(1), forest.FindSet(4));
        Assert.NotEqual(forest.FindSet(4), forest.FindSet(5));
        Assert.Null(forest.FindSet(99));
        Assert.Equal(4, forest.CountSets());
        var groups = forest.GroupItems(Enumerable.Range(1,10).ToArray()).Select(g => g.ToArray()).ToArray();
        AssertGroup(groups, 0,1,2,3); AssertGroup(groups, 4,5,6); AssertGroup(groups, 7,8); AssertGroup(groups, 9);
    }

    [Fact]
    public void Group_by_and_cached_key_follow_transitive_union_closure()
    {
        var values = new[] { 1,1,7,9,24,1,4,7,3,8 };
        var groups = DisjointSetGrouping.GroupBy(values, (a,b) => Math.Abs(a-b) < 2).Select(g => g.Order().ToArray()).ToArray();
        AssertGroup(groups, 1,1,1); AssertGroup(groups, 3,4); AssertGroup(groups, 7,7,8,9); AssertGroup(groups, 24);
        var keyed = DisjointSetGrouping.GroupByCachedKey(values, x => x, (a,b) => Math.Abs(a-b) < 2)
            .Select(g => g.Order().ToArray()).ToArray();
        AssertGroup(keyed, 1,1,1); AssertGroup(keyed, 3,4); AssertGroup(keyed, 7,7,8,9); AssertGroup(keyed, 24);
    }

    private static void AssertGroup(int[][] groups, params int[] expected) => Assert.True(groups.Any(g => g.SequenceEqual(expected)), $"Missing group [{string.Join(',', expected)}]");
}
