using VisionCortex;
using VisionCortex.PolyPartition;
using Xunit;

namespace VisionCortex.Tests;

public sealed class PolygonModelTests
{
    [Fact]
    public void PolygonModelPreservesOrientationMutationAndFullDump()
    {
        var polygon = Polygon.FromPointsAndIsHole(
            [new(0, 0), new(3, 0), new(3, 2), new(0, 2)], true);
        Assert.True(polygon.IsValid);
        Assert.True(polygon.IsHole);
        Assert.Equal(Orientation.CounterClockwise, polygon.Props.GetOrientation());
        Assert.Equal("4\n1\n0 0\n3 0\n3 2\n0 2", polygon.Props.Dump(false));
        Assert.Equal("4\n1\n0 0\n3 0\n3 2\n0 2", polygon.Props.Dump(true));

        polygon.Props.SetOrientation(Orientation.Clockwise);
        Assert.Equal(Orientation.Clockwise, polygon.Props.GetOrientation());
        Assert.Equal(new PointF64(0, 2), polygon.GetPoint(0));
        var clone = polygon.Clone();
        clone.SetPoint(0, new(9, 9));
        Assert.Equal(new PointF64(0, 2), polygon.GetPoint(0));
    }

    [Fact]
    public void PolygonValidityDefaultsAndVertexInfoMatchRustShapes()
    {
        var empty = new Polygon();
        Assert.False(empty.IsValid);
        Assert.Equal(Orientation.None, empty.Props.GetOrientation());
        Assert.Null(empty.Props.GetPointSafe(0));
        Assert.Null(empty.Props.GetPointSafe(nuint.MaxValue));
        var triangle = Polygon.Triangle(new(0, 0), new(1, 0), new(0, 1));
        Assert.True(triangle.IsValid);
        Assert.Equal((nuint)3, triangle.NumPoints);
        Assert.Equal(3, triangle.PointCount);
        var vertex = new PartitionVertex();
        var info = new PartitionVertexInfo(true, false, true, new(4, 5), 1.25);
        vertex.SetInfo(info);
        Assert.Equal(info, vertex.GetInfo());
        Assert.Equal(0, vertex.Previous);
        Assert.Equal(0, vertex.Next);

        vertex.PreviousUSize = nuint.MaxValue;
        vertex.NextUSize = nuint.MaxValue;
        Assert.Equal(nuint.MaxValue, vertex.PreviousUSize);
        Assert.Equal(nuint.MaxValue, vertex.NextUSize);
        Assert.Throws<OverflowException>(() => _ = vertex.Previous);
        Assert.Throws<OverflowException>(() => _ = vertex.Next);
    }
}
