using VisionCortex;
using VisionCortex.PolyPartition;
using Xunit;

namespace VisionCortex.Tests;

public sealed class OptimalTriangulationTests
{
    [Fact]
    public void PinnedHexagonMatchesCompleteOptimalDpTriangleSequence()
    {
        var polygon = Polygon.FromPointsAndIsHole(
            [new(60, 40), new(200, 40), new(220, 110), new(200, 180), new(60, 180), new(40, 110)], false);
        var result = OptimalTriangulation.Triangulate(polygon);
        Assert.True(result.IsOk, result.Error);
        Assert.Equal(
            "4\n" +
            "3\n0\n60 40\n60 180\n40 110\n" +
            "3\n0\n60 40\n200 40\n60 180\n" +
            "3\n0\n200 40\n200 180\n60 180\n" +
            "3\n0\n200 40\n220 110\n200 180",
            Dump(result.Value!));
    }

    [Fact]
    public void OptimalDpPreservesPinnedHoleRejectionAndTriangleFastPath()
    {
        var triangle = Polygon.Triangle(new(0, 0), new(2, 0), new(0, 2));
        var trivial = OptimalTriangulation.Triangulate(triangle);
        Assert.True(trivial.IsOk);
        Assert.Equal(triangle.Props.Points, trivial.Value![0].Props.Points);
        var hole = Polygon.FromPointsAndIsHole([new(0, 0), new(1, 0), new(0, 1)], true);
        var failure = OptimalTriangulation.TriangulateAll([hole]);
        Assert.False(failure.IsOk);
        Assert.Equal("Input polygon cannot be a hole in optimal dp!", failure.Error);
    }

    private static string Dump(IReadOnlyList<Polygon> polygons)
    {
        var lines = new List<string> { polygons.Count.ToString() };
        lines.AddRange(polygons.Select(p => p.Props.Dump(false)));
        return string.Join("\n", lines);
    }
}
