using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class PathGeometryTests
{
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
