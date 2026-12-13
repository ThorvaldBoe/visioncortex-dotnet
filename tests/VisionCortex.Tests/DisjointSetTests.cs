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
        Assert.Equal((nuint)4, forest.CountSets());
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

    [Fact]
    public void Grouping_preserves_pinned_reverse_order_and_cached_key_call_count()
    {
        var values = new[] { 0, 1, 2, 9, 10, 20, 20 };
        var groups = DisjointSetGrouping.GroupBy(values, static (a, b) => Math.Abs(a - b) <= 1);
        Assert.Equal(new[] { new[] { 20, 20 }, new[] { 10, 9 }, new[] { 2, 1, 0 } }, groups.Select(g => g.ToArray()));

        var extracted = new List<int>();
        var cached = DisjointSetGrouping.GroupByCachedKey(values, value => { extracted.Add(value); return value; }, static (a, b) => Math.Abs(a - b) <= 1);
        Assert.Equal(values, extracted);
        Assert.Equal(groups.Select(g => string.Join(',', g)), cached.Select(g => string.Join(',', g)));
    }

    [Fact]
    public void Duplicate_sets_unknown_unions_and_missing_group_items_match_the_pinned_source()
    {
        var forest = new Forests<int>();
        forest.MakeSet(5); forest.MakeSet(5); forest.MakeSet(8); forest.Union(5, 99); forest.Union(99, 8);
        Assert.Equal((nuint)2, forest.CountSets());
        Assert.NotEqual(forest.FindSet(5), forest.FindSet(8));
        Assert.Equal(new nuint[][] { [0], [1, 3], [2] }, forest.GroupItems(new[] { 5, 99, 8, 99 }).Select(g => g.ToArray()).OrderBy(g => g[0]));
    }

    [Fact]
    public void Deterministic_union_sequence_matches_every_pinned_representative_and_group()
    {
        var forest = new Forests<int>();
        for (var item = 0; item < 16; item++) forest.MakeSet(item);
        uint state = 0x00c0ffee;
        for (var i = 0; i < 40; i++)
        {
            state = unchecked(state * 1_664_525 + 1_013_904_223);
            var a = (int)(state % 16);
            state = unchecked(state * 1_664_525 + 1_013_904_223);
            var b = (int)(state % 16);
            forest.Union(a, b);
        }
        Assert.Equal(new[]
        {
            "Label(0)", "Label(12)", "Label(2)", "Label(6)", "Label(4)", "Label(0)", "Label(6)", "Label(10)",
            "Label(8)", "Label(4)", "Label(10)", "Label(14)", "Label(12)", "Label(8)", "Label(14)", "Label(2)",
        }, Enumerable.Range(0, 16).Select(item => forest.FindSet(item)!.Value.ToString()));
        var groups = forest.GroupItems(Enumerable.Range(0, 16).ToArray())
            .Select(group => group.Order().ToArray()).OrderBy(group => group[0]).ToArray();
        Assert.Equal(new[]
        {
            new nuint[] { 0, 5 }, new nuint[] { 1, 12 }, new nuint[] { 2, 15 }, new nuint[] { 3, 6 },
            new nuint[] { 4, 9 }, new nuint[] { 7, 10 }, new nuint[] { 8, 13 }, new nuint[] { 11, 14 },
        }, groups);
    }

    [Fact]
    public void Label_conversion_preserves_rust_usize_to_u32_truncation()
    {
        if (IntPtr.Size == 4) return;
        Assert.Equal("Label(7)", Label.From(((nuint)1 << 32) + 7).ToString());
        Assert.Equal("Label(4294967295)", Label.From(unchecked((nuint)ulong.MaxValue)).ToString());
    }

    private static void AssertGroup(int[][] groups, params int[] expected) => Assert.True(groups.Any(g => g.SequenceEqual(expected)), $"Missing group [{string.Join(',', expected)}]");
    private static void AssertGroup(nuint[][] groups, params int[] expected) => Assert.True(groups.Any(g => g.SequenceEqual(expected.Select(static value => (nuint)value))), $"Missing group [{string.Join(',', expected)}]");
}
