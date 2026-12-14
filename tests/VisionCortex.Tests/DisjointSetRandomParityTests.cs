using Xunit;

namespace VisionCortex.Tests;

public sealed class DisjointSetRandomParityTests
{
    [Fact]
    public void Seeded_large_union_sequences_match_all_pinned_roots_and_group_memberships()
    {
        var output = new List<string>();
        foreach (var seed in new uint[] { 0x00c0ffee, 0x12345678, 0xdeadbeef, 0x0badf00d })
        {
            var forest = new Forests<uint>();
            for (uint item = 0; item < 512; item++) forest.MakeSet(item);
            var state = seed;
            for (uint operation = 0; operation < 4096; operation++)
            {
                state = unchecked(state * 1_664_525 + 1_013_904_223);
                var a = state % 512;
                state = unchecked(state * 1_664_525 + 1_013_904_223);
                var b = state % 512;
                if (operation % 31 == 0) a += 512;
                if (operation % 47 == 0) b += 512;
                forest.Union(a, b);
            }

            var roots = Enumerable.Range(0, 512).Select(item => forest.FindSet((uint)item)!.Value.ToString()).ToArray();
            var query = Enumerable.Range(0, 512).Select(item => (uint)item).Concat([9000u, 9001u, 9000u]).ToArray();
            var groups = forest.GroupItems(query).Select(group => group.Order().ToArray()).OrderBy(group => group, Comparer<nuint[]>.Create(Compare)).Select(group => string.Join(',', group));
            output.Add($"[seed={seed:x8}] sets={forest.CountSets()}");
            output.Add($"roots={string.Join(',', roots)}");
            output.Add($"groups={string.Join(';', groups)}");
        }

        var larger = new Forests<uint>();
        for (uint item = 0; item < 1024; item++) larger.MakeSet(item);
        uint largerState = 0xa551_1024;
        for (uint operation = 0; operation < 16384; operation++)
        {
            largerState = unchecked(largerState * 1_664_525 + 1_013_904_223);
            var a = largerState % 1024;
            largerState = unchecked(largerState * 1_664_525 + 1_013_904_223);
            var b = largerState % 1024;
            if (operation % 17 == 0) a += 1024;
            if (operation % 29 == 0) b += 1024;
            larger.Union(a, b);
        }
        var largerRoots = Enumerable.Range(0, 1024).Select(item => larger.FindSet((uint)item)!.Value.ToString()).ToArray();
        var largerQuery = Enumerable.Range(0, 1024).Select(item => (uint)item).Concat([9000u, 9001u, 9000u]).ToArray();
        var largerGroups = larger.GroupItems(largerQuery).Select(group => group.Order().ToArray())
            .OrderBy(group => group, Comparer<nuint[]>.Create(Compare)).Select(group => string.Join(',', group));
        output.Add($"[seed=a5511024] sets={larger.CountSets()}");
        output.Add($"roots={string.Join(',', largerRoots)}");
        output.Add($"groups={string.Join(';', largerGroups)}");

        var largest = new Forests<uint>();
        for (uint item = 0; item < 4096; item++) largest.MakeSet(item);
        uint largestState = 0x4c41_5247;
        for (uint operation = 0; operation < 65536; operation++)
        {
            largestState = unchecked(largestState * 1_664_525 + 1_013_904_223);
            var a = largestState % 4096;
            largestState = unchecked(largestState * 1_664_525 + 1_013_904_223);
            var b = largestState % 4096;
            if (operation % 13 == 0) a += 4096;
            if (operation % 23 == 0) b += 4096;
            largest.Union(a, b);
        }
        var largestRoots = Enumerable.Range(0, 4096).Select(item => largest.FindSet((uint)item)!.Value.ToString()).ToArray();
        var largestQuery = Enumerable.Range(0, 4096).Select(item => (uint)item).Concat([9000u, 9001u, 9000u]).ToArray();
        var largestGroups = largest.GroupItems(largestQuery).Select(group => group.Order().ToArray())
            .OrderBy(group => group, Comparer<nuint[]>.Create(Compare)).Select(group => string.Join(',', group));
        output.Add($"[seed=large4096] sets={largest.CountSets()}");
        output.Add($"roots={string.Join(',', largestRoots)}");
        output.Add($"groups={string.Join(';', largestGroups)}");

        var capacityProbe = new Forests<uint>();
        for (uint item = 0; item < 16384; item++) capacityProbe.MakeSet(item);
        uint capacityState = 0x4341_5031;
        for (uint operation = 0; operation < 262144; operation++)
        {
            capacityState = unchecked(capacityState * 1_664_525 + 1_013_904_223);
            var a = capacityState % 16384;
            capacityState = unchecked(capacityState * 1_664_525 + 1_013_904_223);
            var b = capacityState % 16384;
            if (operation % 31 == 0) a += 16384;
            if (operation % 47 == 0) b += 16384;
            capacityProbe.Union(a, b);
        }
        var capacityRoots = Enumerable.Range(0, 16384).Select(item => capacityProbe.FindSet((uint)item)!.Value.ToString()).ToArray();
        var capacityQuery = Enumerable.Range(0, 16384).Select(item => (uint)item).Concat([9000u, 9001u, 9000u]).ToArray();
        var capacityGroups = capacityProbe.GroupItems(capacityQuery).Select(group => group.Order().ToArray())
            .OrderBy(group => group, Comparer<nuint[]>.Create(Compare)).Select(group => string.Join(',', group));
        output.Add($"[seed=capacity16384] sets={capacityProbe.CountSets()}");
        output.Add($"roots={string.Join(',', capacityRoots)}");
        output.Add($"groups={string.Join(';', capacityGroups)}");

        var actual = string.Join('\n', output) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "DisjointSets", "random-sequences.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    private static int Compare(nuint[] left, nuint[] right)
    {
        var length = Math.Min(left.Length, right.Length);
        for (var index = 0; index < length; index++)
        {
            var compare = left[index].CompareTo(right[index]);
            if (compare != 0) return compare;
        }
        return left.Length.CompareTo(right.Length);
    }
}
