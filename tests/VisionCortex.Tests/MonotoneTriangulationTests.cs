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

    private static string Dump(IReadOnlyList<Polygon> polygons)
    {
        var lines = new List<string> { polygons.Count.ToString() };
        lines.AddRange(polygons.Select(p => p.Props.Dump(false)));
        return string.Join("\n", lines);
    }
}
