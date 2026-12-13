using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class PathGeometryTests
{
    [Fact]
    public void Seeded_and_edge_case_segment_intersections_match_exact_pinned_util_outputs()
    {
        static ulong Next(ref ulong state)
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            return state;
        }

        static double Coordinate(ref ulong state) => ((long)(Next(ref state) % 2_000_001UL) - 1_000_000) / 1024.0;
        static string Bits(double value) => double.IsNaN(value)
            ? "nan"
            : unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16");
        static string Emit(PointF64 p1, PointF64 p2, PointF64 p3, PointF64 p4)
        {
            var result = PathGeometry.FindIntersection(p1, p2, p3, p4);
            if (result is null) return "none";
            var value = result.Value;
            return $"some|{Bits(value.Point.X)}|{Bits(value.Point.Y)}|{Bits(value.Intersection.Mua)}|{Bits(value.Intersection.Mub)}";
        }

        var lines = new List<string>(520);
        var state = 0x1A7E_5EC7_0D15_CA11UL;
        for (var index = 0; index < 512; index++)
        {
            var points = new PointF64[4];
            for (var point = 0; point < points.Length; point++)
                points[point] = new(Coordinate(ref state), Coordinate(ref state));
            lines.Add($"random={index:000}|{Emit(points[0], points[1], points[2], points[3])}");
        }

        var cases = new (string Name, PointF64[] Points)[]
        {
            ("cross", [new(0, 0), new(2, 0), new(1, -1), new(1, 1)]),
            ("parallel", [new(0, 0), new(2, 0), new(0, 1), new(2, 1)]),
            ("coincident", [new(0, 0), new(2, 0), new(1, 0), new(1, 0)]),
            ("epsilon-boundary", [new(0, 0), new(1, 0), new(0, 0), new(1, 1e-7)]),
            ("below-epsilon", [new(0, 0), new(1, 0), new(0, 0), new(1, 0.999e-7)]),
            ("large-finite", [new(-1e150, 0), new(1e150, 0), new(0, -1e150), new(0, 1e150)]),
            ("small-finite", [new(-1e-150, 0), new(1e-150, 0), new(0, -1e-150), new(0, 1e-150)]),
            ("signed-zero", [new(-0.0, -0.0), new(-0.0, -0.0), new(0.0, 0.0), new(0.0, 0.0)]),
        };
        foreach (var item in cases) lines.Add($"{item.Name}|{Emit(item.Points[0], item.Points[1], item.Points[2], item.Points[3])}");

        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", "intersections.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Segment_intersections_match_cross_touch_and_endpoint_cases()
    {
        AssertIntersection(new(0, 0), new(2, 0), new(1, -1), new(1, 1), new(1, 0), 0.5, 0.5);
        AssertIntersection(new(0, 0), new(2, 2), new(0, 2), new(2, 0), new(1, 1), 0.5, 0.5);
        AssertIntersection(new(0, 0), new(1, 0), new(1, 0), new(1, 1), new(1, 0), 1, 0);
        AssertIntersection(new(0, 0), new(2, 0), new(1, 0), new(1, 1), new(1, 0), 0.5, 0);
    }

    [Fact]
    public void Coincident_lines_return_midpoint_nan_parameters_and_parallel_lines_return_none()
    {
        var coincident = PathGeometry.FindIntersection(new(0, 0), new(2, 0), new(1, 0), new(1, 0));
        Assert.NotNull(coincident);
        Assert.Equal(new PointF64(1, 0), coincident!.Value.Point);
        Assert.True(coincident.Value.Intersection.Coincide());
        Assert.Equal(new Intersection(double.NaN, double.NaN), coincident.Value.Intersection);

        Assert.Null(PathGeometry.FindIntersection(new(0, 0), new(2, 0), new(1, 1), new(1, 1)));
    }

    [Fact]
    public void Intersection_inside_and_outside_use_the_upstream_endpoint_tolerance()
    {
        var crossingOutside = PathGeometry.FindIntersection(new(0, 0), new(1, 0), new(2, -1), new(2, 1));
        Assert.NotNull(crossingOutside);
        Assert.True(crossingOutside.Value.Intersection.Outside());
        Assert.False(crossingOutside.Value.Intersection.Inside());

        Assert.True(new Intersection(-0.001, 1.001).Inside());
        Assert.False(new Intersection(-0.0011, 0.5).Inside());
    }

    [Fact]
    public void Intersection_negligible_boundary_and_nonfinite_inputs_match_pinned_rust()
    {
        var exactEpsilon = PathGeometry.FindIntersection(
            new(0, 0), new(1, 0), new(0, 0), new(1, 1e-7));
        Assert.NotNull(exactEpsilon);
        Assert.Equal(0, exactEpsilon!.Value.Intersection.Mua);

        var belowEpsilon = PathGeometry.FindIntersection(
            new(0, 0), new(1, 0), new(0, 0), new(1, 0.999e-7));
        Assert.NotNull(belowEpsilon);
        Assert.True(belowEpsilon!.Value.Intersection.Coincide());

        var nonfinite = PathGeometry.FindIntersection(
            new(double.NaN, 0), new(1, 0), new(0, 1), new(1, 1));
        Assert.NotNull(nonfinite);
        Assert.True(double.IsNaN(nonfinite!.Value.Point.X));
        Assert.True(double.IsNaN(nonfinite.Value.Intersection.Mua));
        Assert.True(double.IsNaN(nonfinite.Value.Intersection.Mub));

        var infinite = PathGeometry.FindIntersection(
            new(double.PositiveInfinity, 0), new(1, 0), new(0, 1), new(1, 1));
        Assert.NotNull(infinite);
        Assert.True(double.IsNaN(infinite!.Value.Point.X));
        Assert.True(double.IsNaN(infinite.Value.Point.Y));
        Assert.True(double.IsNaN(infinite.Value.Intersection.Mua));
        Assert.True(double.IsNaN(infinite.Value.Intersection.Mub));

        var maximum = double.MaxValue;
        var degenerate = PathGeometry.FindIntersection(
            new(maximum, maximum), new(maximum, maximum),
            new(maximum, maximum), new(maximum, maximum));
        Assert.NotNull(degenerate);
        Assert.True(double.IsPositiveInfinity(degenerate!.Value.Point.X));
        Assert.True(double.IsPositiveInfinity(degenerate.Value.Point.Y));
        Assert.True(degenerate.Value.Intersection.Coincide());

        var signedZero = PathGeometry.FindIntersection(
            new(-0.0, -0.0), new(-0.0, -0.0), new(0.0, 0.0), new(0.0, 0.0));
        Assert.NotNull(signedZero);
        Assert.Equal(long.MinValue, BitConverter.DoubleToInt64Bits(signedZero!.Value.Point.X));
        Assert.Equal(long.MinValue, BitConverter.DoubleToInt64Bits(signedZero.Value.Point.Y));
        Assert.True(signedZero.Value.Intersection.Coincide());

        Assert.True(new Intersection(-0.001, 1.001).Inside());
        Assert.True(new Intersection(-0.0010001, 0.5).Outside());
    }

    private static void AssertIntersection(PointF64 p1, PointF64 p2, PointF64 p3, PointF64 p4,
        PointF64 expectedPoint, double mua, double mub)
    {
        var result = PathGeometry.FindIntersection(p1, p2, p3, p4);
        Assert.NotNull(result);
        Assert.Equal(expectedPoint, result!.Value.Point);
        Assert.Equal(new Intersection(mua, mub), result.Value.Intersection);
    }
}
