using VisionCortex;
using VisionCortex.PolyPartition;
using Xunit;

namespace VisionCortex.Tests;

public sealed class EarClippingTests
{
    [Fact]
    public void PinnedVisionCortexHexagonMatchesAllEarClippingTriangleCoordinates()
    {
        var polygon = Polygon.FromPointsAndIsHole(
        [
            new(60, 40), new(200, 40), new(220, 110),
            new(200, 180), new(60, 180), new(40, 110),
        ], false);
        var result = EarClipping.Triangulate(polygon);
        Assert.True(result.IsOk, result.Error);
        Assert.Equal(
            "4\n" +
            "3\n0\n40 110\n60 40\n200 40\n" +
            "3\n0\n40 110\n200 40\n220 110\n" +
            "3\n0\n40 110\n220 110\n200 180\n" +
            "3\n0\n40 110\n200 180\n60 180",
            Dump(result.Value!));
    }

    [Fact]
    public void EarClippingPreservesTriangleAndReturnsSourceFailureForInvalidInput()
    {
        var triangle = Polygon.Triangle(new(0, 0), new(2, 0), new(0, 2));
        var trivial = EarClipping.Triangulate(triangle);
        Assert.True(trivial.IsOk);
        Assert.Equal(triangle.Props.Points, trivial.Value![0].Props.Points);
        var invalid = EarClipping.Triangulate(new Polygon());
        Assert.False(invalid.IsOk);
        Assert.Equal("Input polygon is invalid.", invalid.Error);
        var all = EarClipping.TriangulateAll([triangle, new Polygon()]);
        Assert.False(all.IsOk);
        Assert.Equal(invalid.Error, all.Error);
    }

    private static string Dump(IReadOnlyList<Polygon> polygons)
    {
        var lines = new List<string> { polygons.Count.ToString() };
        lines.AddRange(polygons.Select(p => p.Props.Dump(false)));
        return string.Join("\n", lines);
    }
}
