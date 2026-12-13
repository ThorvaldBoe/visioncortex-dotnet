using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class ClusterTests
{
    [Fact]
    public void Connected_cluster_usize_lengths_sizes_and_indices_match_pinned_outputs()
    {
        static string Capture(Func<nuint> operation)
        {
            try { return operation().ToString(System.Globalization.CultureInfo.InvariantCulture); }
            catch { return "panic"; }
        }

        var empty = new BinaryImage().ToClusters(false);
        var nativeEmpty = new BinaryImage(nuint.MaxValue, 0).ToClusters(false);
        var clusters = BinaryImage.FromString("*---\n----\n--**\n").ToClusters(false);
        var lines = new List<string>
        {
            $"empty|len={empty.Len()}|is-empty={empty.IsEmpty.ToString().ToLowerInvariant()}|max-index={Capture(() => empty.GetCluster(nuint.MaxValue).Size)}",
            $"native-empty|len={nativeEmpty.Len()}|is-empty={nativeEmpty.IsEmpty.ToString().ToLowerInvariant()}",
            $"clusters|len={clusters.Len()}|is-empty={clusters.IsEmpty.ToString().ToLowerInvariant()}"
        };
        for (nuint index = 0; index < clusters.Len(); index++)
            lines.Add($"cluster={index}|size={clusters.GetCluster(index).Size}");
        lines.Add($"max-index={Capture(() => clusters.GetCluster(nuint.MaxValue).Size)}");

        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string profile = "debug";
#else
        const string profile = "release";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Clusters", $"usize-api-{profile}.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void FourConnectedComponentsRetainScanOrderAndLocalMasks()
    {
        var image = BinaryImage.FromString("*--\n-*-\n--*");
        var clusters = image.ToClusters();
        Assert.Equal(3, clusters.Count);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal((nuint)1, clusters[i].Size);
            Assert.Equal(new PointI32(i, i), Assert.Single(clusters[i].Points));
            Assert.Equal(new BoundingRect(i, i, i + 1, i + 1), clusters[i].Rect);
            Assert.Equal("*\n", clusters[i].ToBinaryImage().ToString());
        }
        Assert.Equal(new BoundingRect(0, 0, 3, 3), clusters.Rect);
    }

    [Fact]
    public void EightConnectedComponentsJoinDiagonalPixelsInRowOrder()
    {
        var image = BinaryImage.FromString("*--\n-*-\n--*");
        var clusters = image.ToClusters(diagonal: true);
        Assert.Equal(1, clusters.Count);
        Assert.Equal([new PointI32(0, 0), new PointI32(1, 1), new PointI32(2, 2)], clusters[0].Points);
        Assert.Equal("*--\n-*-\n--*\n", clusters[0].ToBinaryImage().ToString());
    }

    [Fact]
    public void ComponentMergePreservesUpstreamLabelMergePointOrder()
    {
        var image = BinaryImage.FromString("*-*\n***");
        var cluster = Assert.Single(image.ToClusters().Items);
        Assert.Equal(
            [new PointI32(0, 0), new PointI32(0, 1), new PointI32(1, 1), new PointI32(2, 0), new PointI32(2, 1)],
            cluster.Points);
        Assert.Equal(new BoundingRect(0, 0, 3, 2), cluster.Rect);
    }

    [Fact]
    public void CropNegativeAndUncropPreservePixelGeometry()
    {
        var image = BinaryImage.FromString("-----\n-**--\n--*--\n-----");
        Assert.Equal(new BoundingRect(1, 1, 3, 3), image.GetBoundingRect());
        Assert.Equal("**\n-*\n", image.Crop().ToString());
        Assert.True(image.Negative().GetPixel(0, 0));
        Assert.False(image.Negative().GetPixel(2, 1));
        Assert.Equal("-----\n-**--\n--*--\n-----\n", image.Crop().Uncrop(5, 4).ToString());
    }

    [Fact]
    public void EmptyAndSolidMasksHaveExpectedBoundsAndComponents()
    {
        var empty = new BinaryImage(0, 2);
        Assert.Equal(default, empty.GetBoundingRect());
        Assert.Empty(empty.ToClusters().Items);
        Assert.Equal(0, empty.Crop().Width);

        var solid = BinaryImage.FromString("**\n**");
        var cluster = Assert.Single(solid.ToClusters().Items);
        Assert.Equal([new PointI32(0, 0), new PointI32(1, 0), new PointI32(0, 1), new PointI32(1, 1)], cluster.Points);
        Assert.Equal(new BoundingRect(0, 0, 2, 2), cluster.Rect);
    }

    [Theory]
    [InlineData("***\n***\n-*-")]
    [InlineData("***---\n******\n---***")]
    [InlineData("---***\n******\n***---")]
    [InlineData("*--\n**-\n-**")]
    [InlineData("*---\n****\n--**")]
    [InlineData("***---***\n*********\n---***---")]
    public void BreakClusterMatchesPinnedRustFixtures(string source)
    {
        var cluster = Assert.Single(BinaryImage.FromString(source).ToClusters().Items);
        var result = Cluster.BreakCluster(cluster);

        switch (source)
        {
            case "***\n***\n-*-":
                AssertBreak(result, ["***\n***\n-*-\n"], [new(0, 0)]);
                break;
            case "***---\n******\n---***":
                AssertBreak(result, ["***\n***\n", "-**\n***\n"], [new(0, 0), new(3, 1)]);
                break;
            case "---***\n******\n***---":
                AssertBreak(result, ["***\n-**\n", "***\n***\n"], [new(3, 0), new(0, 1)]);
                break;
            case "*--\n**-\n-**":
            case "*---\n****\n--**":
                AssertBreak(result, [source + "\n"], [new(0, 0)]);
                break;
            case "***---***\n*********\n---***---":
                AssertBreak(result, ["***\n***\n", "***\n-**\n", "-**\n***\n"], [new(0, 0), new(6, 0), new(3, 1)]);
                break;
        }
    }

    [Fact]
    public void BreakClusterMatchesCompletePinnedRustPointsBoundsAndMasks()
    {
        static string Capture(string name, string source)
        {
            var cluster = Assert.Single(BinaryImage.FromString(source).ToClusters().Items);
            var result = Cluster.BreakCluster(cluster);
            var output = result.Items.Select(piece =>
            {
                var points = string.Join(';', piece.Points.Select(p => $"{p.X},{p.Y}"));
                var mask = piece.ToBinaryImage().ToString().Replace("\r", "").Replace("\n", "/").TrimEnd('/');
                return $"{piece.Rect.Left}:{piece.Rect.Top}:{piece.Rect.Right}:{piece.Rect.Bottom}:{points}:{mask}";
            });
            return $"{name}|{result.Count}|{string.Join("||", output)}";
        }

        var actual = string.Join('\n', new[]
        {
            Capture("noop", "***\n***\n-*-"),
            Capture("split", "***---\n******\n---***"),
            Capture("split-alt", "---***\n******\n***---"),
            Capture("cannot-split-small", "*--\n**-\n-**"),
            Capture("cannot-split-short", "*---\n****\n--**"),
            Capture("recursive-split", "***---***\n*********\n---***---"),
        }) + "\n";

        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Clusters", "break-cluster.snap"));
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void BreakClusterRecursiveAppendsToTheSuppliedOutput()
    {
        var cluster = Assert.Single(BinaryImage.FromString("***---\n******\n---***").ToClusters().Items);
        var output = new Clusters();
        output.AddCluster(Assert.Single(BinaryImage.FromString("*").ToClusters().Items));

        Cluster.BreakClusterRecursive(cluster, output);

        Assert.Equal(3, output.Count);
        Assert.Equal("*\n", output[0].ToBinaryImage().ToString());
        Assert.Equal("***\n***\n", output[1].ToBinaryImage().ToString());
        Assert.Equal("-**\n***\n", output[2].ToBinaryImage().ToString());
    }

    private static void AssertBreak(Clusters actual, string[] masks, PointI32[] origins)
    {
        Assert.Equal(masks.Length, actual.Count);
        for (var i = 0; i < masks.Length; i++)
        {
            Assert.Equal(masks[i], actual[i].ToBinaryImage().ToString());
            Assert.Equal(origins[i], new PointI32(actual[i].Rect.Left, actual[i].Rect.Top));
        }
    }

    [Fact]
    public void BoundingRectUsesExclusiveEdgesAndTouchInclusiveIntersectionRules()
    {
        var rect = new BoundingRect();
        rect.AddXY(-2, 4);
        rect.AddXY(0, 5);
        Assert.Equal(new BoundingRect(-2, 4, 1, 6), rect);
        Assert.True(rect.Hit(new BoundingRect(1, 6, 3, 8)));
        Assert.False(rect.Intersect(new BoundingRect(-1, 4, 0, 5)));
        Assert.True(rect.Contains(new BoundingRect(-2, 4, 1, 6)));
        Assert.Equal(new BoundingRect(-2, 4, 1, 7), rect.Squared());
    }
}
