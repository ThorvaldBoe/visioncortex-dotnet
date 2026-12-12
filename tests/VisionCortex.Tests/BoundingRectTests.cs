using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class BoundingRectTests
{
    [Fact]
    public void IntegerRectMatchesPinnedGeometryAndBoundaryTraversal()
    {
        var rect = BoundingRect.NewXYWH(0, 0, 5, 6);
        Assert.Equal(new PointI32(2, 3), rect.Center);
        Assert.Equal(4, BoundingRect.NewXYWH(0, 0, 2, 1).AspectRatioDoubled);
        Assert.Equal(new PointI32(1, 1), rect.ClosestPointInside(new(0, 0)));
        Assert.Equal(new PointI32(-1, -1), rect.ClosestPointOutside(new(0, 0)));

        var clockwise = rect.BoundaryPointsFrom(new(0, 0), true);
        Assert.Equal(22, clockwise.Count);
        Assert.Equal(new PointI32(0, 0), clockwise[0]);
        Assert.Equal(new PointI32(1, 0), clockwise[1]);
        Assert.Equal(new PointI32(0, 1), clockwise[^1]);
        var counterclockwise = rect.BoundaryPointsFrom(new(5, 6), false);
        Assert.Equal(22, counterclockwise.Count);
        Assert.Equal(new PointI32(5, 6), counterclockwise[0]);
        Assert.Equal(new PointI32(5, 5), counterclockwise[1]);
        Assert.Equal(new PointI32(4, 6), counterclockwise[^1]);
    }

    [Fact]
    public void FloatingBoundsFloorCeilAndMergeLikePinnedSource()
    {
        var empty = BoundingRectF64.Empty;
        Assert.True(empty.IsEmpty);
        empty.AddPoint(new(1.25, -2.5));
        empty.AddPoint(new(3.1, 4.01));
        Assert.Equal(new BoundingRect(1, -3, 4, 5), empty.ToRect());
        var other = BoundingRectF64.NewXYWH(-1.1, 0.25, 0.3, 1.0);
        empty.Merge(other);
        Assert.Equal(new BoundingRect(-2, -3, 4, 5), empty.ToRect());
        Assert.Equal(4.2, empty.Width, 10);
    }

    [Fact]
    public void BoundAggregatesAndExpansionPreserveExpectedGrouping()
    {
        var a = BoundingRect.NewXYWH(1, 1, 1, 1);
        var b = BoundingRect.NewXYWH(3, 3, 1, 1);
        Assert.Equal(new BoundingRect(1, 1, 4, 4), BoundingRectHelpers.EnclosingBound([a, b]));
        Assert.Equal(1, BoundingRectHelpers.AverageWidth(new[] { a, b }));
        Assert.Equal(new BoundStat(1, 1, 1, 1, 1), BoundStat.Calculate(new[] { a, b }));
        Assert.Equal(new BoundingRect(-1, 0, 4, 3), BoundingRectHelpers.Expand(a, 2, 1));
        var groups = BoundingRectHelpers.MergeExpand(new[] { a, b }, 1, 1);
        Assert.Single(groups);
        Assert.Equal(new[] { b, a }, groups[0]);
        Assert.Throws<DivideByZeroException>(() => BoundStat.Calculate(Array.Empty<BoundingRect>()));
    }

    [Fact]
    public void BoundaryContainmentAndOverlapRulesMatchPinnedSourceCases()
    {
        var rect = BoundingRect.NewXYWH(0, 0, 5, 6);
        Assert.True(rect.HavePointOnBoundary(new(0, 0)));
        Assert.True(rect.HavePointOnBoundary(new(5, 6)));
        Assert.False(rect.HavePointOnBoundary(new(1, 1)));
        Assert.True(rect.HavePointOnBoundary(new(-2, 0), 2));
        Assert.False(rect.HavePointOnBoundary(new(-2, 1), 2));
        Assert.True(rect.HavePointInside(new(1, 1)));
        Assert.False(rect.HavePointInside(new(0, 1)));
        Assert.True(rect.HavePointOnBoundaryOrInside(new(0, 1), 0));

        var outer = BoundingRect.NewXYWH(0, 0, 4, 4);
        var inner = BoundingRect.NewXYWH(0, 0, 2, 2);
        Assert.True(outer.Contains(inner));
        Assert.False(inner.Contains(outer));
        Assert.True(outer.Contains(outer));
        Assert.False(outer.Intersect(inner));
        Assert.False(outer.Intersect(outer));
        Assert.True(outer.Hit(BoundingRect.NewXYWH(4, 4, 2, 2)));
        Assert.True(outer.Intersect(BoundingRect.NewXYWH(4, 4, 2, 2)));
        Assert.False(outer.Hit(BoundingRect.NewXYWH(5, 5, 1, 1)));
        Assert.False(outer.Intersect(BoundingRect.NewXYWH(5, 5, 1, 1)));

        var clipped = BoundingRect.NewXYWH(1, 1, 3, 3);
        clipped.Clip(BoundingRect.NewXYWH(0, 0, 3, 3));
        Assert.Equal(BoundingRect.NewXYWH(1, 1, 2, 2), clipped);
    }
}
