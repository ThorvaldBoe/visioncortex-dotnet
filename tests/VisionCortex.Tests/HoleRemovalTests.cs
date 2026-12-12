using VisionCortex;
using VisionCortex.PolyPartition;
using Xunit;

namespace VisionCortex.Tests;

public sealed class HoleRemovalTests
{
    [Fact]
    public void PinnedHexagonHoleBridgeMatchesEveryOutputVertex()
    {
        var input = new[]
        {
            Polygon.FromPointsAndIsHole(
                [new(60, 40), new(200, 40), new(220, 110), new(200, 180), new(60, 180), new(40, 110)], false),
            Polygon.FromPointsAndIsHole(
                [new(110, 80), new(90, 140), new(140, 130), new(170, 80)], true),
        };
        var result = HoleRemoval.RemoveHoles(input);
        Assert.True(result.IsOk, result.Error);
        Assert.Equal(
            "1\n" +
            "12\n0\n60 40\n200 40\n220 110\n170 80\n110 80\n90 140\n140 130\n170 80\n220 110\n200 180\n60 180\n40 110",
            Dump(result.Value!));
        Assert.False(result.Value![0].IsHole);
    }

    [Fact]
    public void PinnedHexagonHoleThenEarClippingMatchesAllTenTriangles()
    {
        var joined = HoleRemoval.RemoveHoles([
            Polygon.FromPointsAndIsHole(
                [new(60, 40), new(200, 40), new(220, 110), new(200, 180), new(60, 180), new(40, 110)], false),
            Polygon.FromPointsAndIsHole(
                [new(110, 80), new(90, 140), new(140, 130), new(170, 80)], true),
        ]);
        Assert.True(joined.IsOk, joined.Error);
        var triangles = EarClipping.TriangulateAll(joined.Value!);
        Assert.True(triangles.IsOk, triangles.Error);
        Assert.Equal(
            "10\n" +
            "3\n0\n200 40\n220 110\n170 80\n" +
            "3\n0\n60 40\n200 40\n170 80\n" +
            "3\n0\n60 40\n170 80\n110 80\n" +
            "3\n0\n40 110\n60 40\n110 80\n" +
            "3\n0\n40 110\n110 80\n90 140\n" +
            "3\n0\n60 180\n40 110\n90 140\n" +
            "3\n0\n200 180\n60 180\n90 140\n" +
            "3\n0\n200 180\n90 140\n140 130\n" +
            "3\n0\n220 110\n200 180\n140 130\n" +
            "3\n0\n220 110\n140 130\n170 80",
            Dump(triangles.Value!));
    }

    [Fact]
    public void NoHolePassesThroughAndUnbridgeableHoleReturnsPinnedError()
    {
        var solid = Polygon.FromPointsAndIsHole([new(0, 0), new(4, 0), new(0, 4)], false);
        var noHole = HoleRemoval.RemoveHoles([solid]);
        Assert.True(noHole.IsOk);
        Assert.Equal(solid.Props.Points, noHole.Value![0].Props.Points);
        Assert.NotSame(solid, noHole.Value[0]);
        var hole = Polygon.FromPointsAndIsHole([new(1, 1), new(1, 2), new(2, 1)], true);
        var failed = HoleRemoval.RemoveHoles([hole]);
        Assert.False(failed.IsOk);
        Assert.Equal("No visible polypoint found. Cannot merge hole polygon with a non-hole polygon.", failed.Error);
    }

    private static string Dump(IReadOnlyList<Polygon> polygons)
    {
        var lines = new List<string> { polygons.Count.ToString() };
        lines.AddRange(polygons.Select(p => p.Props.Dump(false)));
        return string.Join("\n", lines);
    }
}
