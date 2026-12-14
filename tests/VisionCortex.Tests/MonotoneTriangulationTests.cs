using VisionCortex;
using VisionCortex.PolyPartition;
using Xunit;

namespace VisionCortex.Tests;

public sealed class MonotoneTriangulationTests
{
    [Fact]
    public void PinnedHexagonDirectMonotoneTriangulationMatchesCompleteTriangleOutput()
    {
        var polygon = Polygon.FromPointsAndIsHole(
            [new(60, 40), new(200, 40), new(220, 110), new(200, 180), new(60, 180), new(40, 110)], false);
        var result = MonotoneTriangulation.Triangulate(polygon);
        Assert.True(result.IsOk, result.Error);
        Assert.Equal(
            "4\n" +
            "3\n0\n60 40\n200 40\n40 110\n" +
            "3\n0\n40 110\n200 40\n220 110\n" +
            "3\n0\n40 110\n220 110\n60 180\n" +
            "3\n0\n60 180\n220 110\n200 180",
            Dump(result.Value!));
    }

    [Fact]
    public void DirectMonotoneTriangulationRejectsConcaveNonMonotonePolygon()
    {
        var polygon = Polygon.FromPointsAndIsHole(
            [new(0, 0), new(4, 0), new(4, 4), new(3, 4), new(3, 1), new(1, 1), new(1, 4), new(0, 4)], false);
        var result = MonotoneTriangulation.Triangulate(polygon);
        Assert.False(result.IsOk);
        Assert.Equal("Input polygon is not monotone.", result.Error);
    }

    [Fact]
    public void PinnedMonotonePipelineMatchesHexagonPartitionAndTriangleOrder()
    {
        var polygon = Polygon.FromPointsAndIsHole(
            [new(60, 40), new(200, 40), new(220, 110), new(200, 180), new(60, 180), new(40, 110)], false);
        var result = MonotonePartitioning.TriangulateAll([polygon]);
        Assert.True(result.IsOk, result.Error);
        Assert.Equal(
            "4\n" +
            "3\n0\n60 40\n200 40\n40 110\n" +
            "3\n0\n40 110\n200 40\n220 110\n" +
            "3\n0\n40 110\n220 110\n60 180\n" +
            "3\n0\n60 180\n220 110\n200 180",
            Dump(result.Value!));
    }

    [Fact]
    public void PinnedMonotonePipelineMatchesHoleFixtureCompleteOutput()
    {
        var polygons = new[]
        {
            Polygon.FromPointsAndIsHole(
                [new(60, 40), new(200, 40), new(220, 110), new(200, 180), new(60, 180), new(40, 110)], false),
            Polygon.FromPointsAndIsHole([new(110, 80), new(90, 140), new(140, 130), new(170, 80)], true),
        };
        var result = MonotonePartitioning.TriangulateAll(polygons);
        Assert.True(result.IsOk, result.Error);
        Assert.Equal(
            "10\n" +
            "3\n0\n110 80\n60 40\n200 40\n" +
            "3\n0\n60 40\n110 80\n40 110\n" +
            "3\n0\n40 110\n110 80\n90 140\n" +
            "3\n0\n40 110\n90 140\n60 180\n" +
            "3\n0\n170 80\n110 80\n200 40\n" +
            "3\n0\n170 80\n200 40\n220 110\n" +
            "3\n0\n170 80\n220 110\n140 130\n" +
            "3\n0\n60 180\n90 140\n140 130\n" +
            "3\n0\n60 180\n140 130\n220 110\n" +
            "3\n0\n60 180\n220 110\n200 180",
            Dump(result.Value!));
    }

    private static string Dump(IReadOnlyList<Polygon> polygons)
    {
        var lines = new List<string> { polygons.Count.ToString() };
        lines.AddRange(polygons.Select(p => p.Props.Dump(false)));
        return string.Join("\n", lines);
    }
}
