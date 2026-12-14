using VisionCortex;
using VisionCortex.PolyPartition;
using System.Globalization;
using Xunit;

namespace VisionCortex.Tests;

public sealed class PolygonUtilitiesTests
{
    [Fact]
    public void PublicEdgeVectorMaintainsApproximateSortAndDuplicateRules()
    {
        var edges = new EdgeVec();
        var low = new ScanLineEdge(1, new(0, 0), new(0, 3));
        var high = new ScanLineEdge(4, new(0, 4), new(0, 7));
        Assert.Same(low, edges.Insert(low)!.Value);
        Assert.Same(high, edges.Insert(high)!.Value);
        Assert.Null(edges.Insert(new(2, new(0, 0), new(0, 3))));
        Assert.Equal((0, 0), edges.Find(new(0, new(0, 0), new(0, 3))));
        Assert.Equal(1, edges.LowerBound(new(0, new(0, 1), new(0, 2))));
        Assert.Equal(2, edges.LowerBound(new(0, new(0, 8), new(0, 9))));
        Assert.Equal(2, edges.Count);
        edges.Remove(high);
        Assert.Equal(1, edges.Count);
    }

    [Fact]
    public void PublicSweepUtilitiesRetainNativeSizedIndices()
    {
        var edges = new EdgeVec();
        var maximum = new ScanLineEdge(nuint.MaxValue, new(0, 0), new(0, 1));
        Assert.NotNull(edges.Insert(maximum));
        var copy = edges.GetEdgeCopy((nuint)0)!;
        var same = edges.FindUSize(new(0, new(0, 0), new(0, 1)));
        var missing = edges.FindUSize(new(0, new(1, 0), new(1, 1)));
        Assert.Equal(nuint.MaxValue, copy.IndexUSize);
        Assert.Equal(((nuint?)0, (nuint)0), same);
        Assert.Equal(((nuint?)null, (nuint)0), missing);
        Assert.Null(edges.GetEdgeCopy(nuint.MaxValue));
        Assert.Equal((nuint)1, edges.Len());
        var vertex = new MonotoneVertex { PreviousUSize = nuint.MaxValue, NextUSize = nuint.MaxValue };
        var state = new DPState { Visible = true, Weight = 1.5, BestVertexUSize = nuint.MaxValue };
        var diagonal = new Diagonal(nuint.MaxValue, (nuint)0);
        var ring = Enumerable.Range(0, 6).Select(i => new MonotoneVertex
        {
            P = new(i, i % 2),
            PreviousUSize = (nuint)(i < 4 ? (i + 3) % 4 : 0),
            NextUSize = (nuint)(i < 4 ? (i + 1) % 4 : 0),
        }).ToList();
        nuint count = 4;
        var types = Enumerable.Repeat(VertexType.Regular, 6).ToList();
        var pointers = new List<EdgeVecPtr?> { null, null, null, null, null, null };
        var helpers = new List<nuint> { nuint.MaxValue, 1, nuint.MaxValue - 1, 3, 4, 5 };
        PolygonUtilities.AddDiagonal(ring, ref count, 0, 2, types, pointers, helpers);

        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Polygon", "utility-usize.snap")).Replace("\r\n", "\n");
        var actual = $"vertex={vertex.PreviousUSize}:{vertex.NextUSize}\nlen={edges.Len()};copy={copy.IndexUSize};same=Ok({same.FoundIndex});missing=Err({missing.InsertIndex});lower={edges.LowerBoundUSize(new(0, new(1, 0), new(1, 1)))}\n";
        actual += $"dp={state.Visible.ToString().ToLowerInvariant()}:{state.Weight.ToString(CultureInfo.InvariantCulture)}:{state.BestVertexUSize};diagonal={diagonal.Index1USize}:{diagonal.Index2USize}\n";
        actual += $"add_diagonal=count:{count};links={ring[0].PreviousUSize}:{ring[0].NextUSize}:{ring[2].PreviousUSize},{ring[2].NextUSize}:{ring[4].PreviousUSize}:{ring[4].NextUSize};helpers={helpers[4]}:{helpers[5]};points={ring[4].P.X}:{ring[5].P.X}\n";
        Assert.Equal(fixture, actual);
        Assert.Equal(nuint.MaxValue, vertex.PreviousUSize);
        Assert.Equal(nuint.MaxValue, vertex.NextUSize);
        Assert.Throws<OverflowException>(() => _ = vertex.Previous);
        Assert.Throws<OverflowException>(() => _ = vertex.Next);
        Assert.Throws<OverflowException>(() => _ = state.BestVertex);
        Assert.Equal(nuint.MaxValue, diagonal.Index1USize);
        Assert.Throws<OverflowException>(() => _ = diagonal.Index1);
        Assert.Equal(nuint.MaxValue, helpers[4]);
        Assert.Equal(nuint.MaxValue - 1, helpers[5]);
    }

    [Fact]
    public void AddDiagonalDuplicatesRingVerticesAndKeepsEdgeReferencesLive()
    {
        var vertices = Enumerable.Range(0, 6).Select(_ => new MonotoneVertex()).ToList();
        for (var i = 0; i < 4; i++)
        {
            vertices[i].P = new(i, i % 2);
            vertices[i].Previous = (i + 3) % 4;
            vertices[i].Next = (i + 1) % 4;
        }
        var first = new EdgeVecPtr(new(0, new(0, 0), new(1, 0)));
        var second = new EdgeVecPtr(new(2, new(2, 0), new(3, 0)));
        var types = Enumerable.Repeat(VertexType.Regular, 6).ToList();
        var pointers = new List<EdgeVecPtr?> { first, null, second, null, null, null };
        var helpers = new List<int> { 10, 11, 12, 13, 0, 0 };
        var count = 4;

        PolygonUtilities.AddDiagonal(vertices, ref count, 0, 2, types, pointers, helpers);

        Assert.Equal(6, count);
        Assert.Equal(5, vertices[0].Next);
        Assert.Equal(4, vertices[2].Next);
        Assert.Equal(4, vertices[1].Previous);
        Assert.Equal(5, vertices[3].Previous);
        Assert.Equal(vertices[0].P, vertices[4].P);
        Assert.Equal(vertices[2].P, vertices[5].P);
        Assert.Same(first, pointers[4]);
        Assert.Same(second, pointers[5]);
        Assert.Equal(4, first.Value.Index);
        Assert.Equal(5, second.Value.Index);
        Assert.Equal(10, helpers[4]);
        Assert.Equal(12, helpers[5]);
    }

    [Fact]
    public void ExportedPolygonPredicatesAndSweepOrderingMatchTheirRustContracts()
    {
        Assert.True(PolygonPredicates.F64Approximately(2.0, 2.0 + 1e-8));
        Assert.True(PolygonPredicates.PointF64Approximately(new(2, 3), new(2 + 1e-8, 3)));
        Assert.True(PolygonUtilities.IsAbove(new(1, 0), new(2, 0)));
        Assert.False(PolygonUtilities.IsAbove(new(3, 0), new(2, 0)));
        Assert.True(new ScanLineEdge(0, new(1, 0), new(1, 3)).IsLeftOf(new(1, new(0, 0), new(0, 3))));
    }

    [Fact]
    public void GeneralPolygonPredicatesMatchPinnedCollinearBoundaryAndDegenerateCases()
    {
        var a = new PointF64(0, 0);
        var b = new PointF64(4, 0);
        var c = new PointF64(0, 4);

        Assert.True(PolygonPredicates.IsConvex(a, b, c));
        Assert.False(PolygonPredicates.IsReflex(a, b, c));
        Assert.True(PolygonPredicates.IsInside(a, b, c, new(1, 1)));
        Assert.False(PolygonPredicates.IsInside(a, b, c, new(2, 0)));
        Assert.False(PolygonPredicates.IsInside(a, b, c, new(4, 4)));
        Assert.True(PolygonPredicates.IsInCone(a, b, c, new(3, 0.5)));
        Assert.True(PolygonPredicates.IsInCone(a, b, c, new(2, 0)));

        Assert.True(PolygonPredicates.Intersects(new(0, 0), new(4, 4), new(0, 4), new(4, 0)));
        Assert.False(PolygonPredicates.Intersects(new(0, 0), new(4, 0), new(4, 0), new(4, 4)));
        Assert.Equal(5, PolygonPredicates.Distance(new(0, 0), new(3, 4)));
        Assert.Equal(default, PolygonPredicates.Normalize(default));
    }

    [Fact]
    public void GeneralPolygonPredicatesPreserveThePinnedFloatingSignRules()
    {
        var zero = new PointF64(0, 0);
        var negativeZero = new PointF64(-0.0, 0);
        var x = new PointF64(1, 0);
        var y = new PointF64(0, 1);

        Assert.True(PolygonPredicates.IsConvex(zero, x, new(2, 0)));
        Assert.False(PolygonPredicates.IsReflex(zero, x, new(2, 0)));
        Assert.False(PolygonPredicates.Intersects(zero, new(double.NaN, 1), x, y));
        Assert.False(PolygonPredicates.Intersects(negativeZero, x, x, y));
        Assert.True(double.IsNaN(PolygonPredicates.Normalize(new(double.PositiveInfinity, 1)).X));
    }
}
