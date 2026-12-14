using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class ShapeArcTests
{
    [Fact]
    public void CircularArcMatchesPinnedHorizontalQuarterControlPoints()
    {
        var arc = ShapeArcs.CircularArc(new(0, 0), new(5, 0), new(5, 5));
        Assert.Equal(4, arc.Points.Count);
        AssertPoint(new(0, -0.00027595), arc.Points[0]);
        AssertPoint(new(2.7671343, 0.00632075), arc.Points[1]);
        AssertPoint(new(4.99367925, 2.2328657), arc.Points[2]);
        AssertPoint(new(5.00027595, 5), arc.Points[3]);
        Assert.Throws<ArgumentException>(() => ShapeArcs.CircularArc(new(0, 0), new(2, 2), new(4, 4)));
    }

    [Fact]
    public void ApproximateCircleEmitsFourConnectedCubicArcs()
    {
        var circle = ShapeArcs.ApproximateCircle(new(10, 20), 20);
        Assert.Equal(13, circle.Points.Count);
        PointF64[] expected =
        [
            new(20, 19.9994481), new(25.5342686, 20.0126415), new(29.9873585, 24.4657314), new(30.0005519, 30),
            new(29.9873585, 35.5342686), new(25.5342686, 39.9873585), new(20, 40.0005519),
            new(14.4657314, 39.9873585), new(10.0126415, 35.5342686), new(9.9994481, 30),
            new(10.0126415, 24.4657314), new(14.4657314, 20.0126415), new(20, 19.9994481),
        ];
        for (var i = 0; i < expected.Length; i++) AssertPoint(expected[i], circle.Points[i]);
    }

    private static void AssertPoint(PointF64 expected, PointF64 actual)
    {
        Assert.Equal(expected.X, actual.X, 12);
        Assert.Equal(expected.Y, actual.Y, 12);
    }
}
