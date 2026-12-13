using VisionCortex;

namespace VisionCortex.PolyPartition;

/// <summary>Vertex links used by the monotone polygon sweep.</summary>
public sealed record MonotoneVertex
{
    private nuint _previous;
    private nuint _next;
    public PointF64 P { get; set; }
    public int Previous { get => checked((int)_previous); set => _previous = (nuint)value; }
    public int Next { get => checked((int)_next); set => _next = (nuint)value; }
    public nuint PreviousUSize { get => _previous; set => _previous = value; }
    public nuint NextUSize { get => _next; set => _next = value; }
}

/// <summary>An edge ordered by its sweep-line position and then vertex index.</summary>
public sealed class ScanLineEdge : IComparable<ScanLineEdge>, IEquatable<ScanLineEdge>
{
    private nuint _index;
    public nuint IndexUSize { get => _index; set => _index = value; }
    public PointF64 P1 { get; set; }
    public PointF64 P2 { get; set; }

    public ScanLineEdge() { }
    public ScanLineEdge(int index, PointF64 p1, PointF64 p2) => (IndexUSize, P1, P2) = ((nuint)index, p1, p2);
    public ScanLineEdge(nuint index, PointF64 p1, PointF64 p2) => (IndexUSize, P1, P2) = (index, p1, p2);

    public int Index
    {
        get => checked((int)_index);
        set => _index = (nuint)value;
    }

    public bool IsSamePositionAs(ScanLineEdge other) =>
        PolygonPredicates.PointApproximately(P1, other.P1) && PolygonPredicates.PointApproximately(P2, other.P2);

    public bool IsLeftOf(ScanLineEdge other)
    {
        if (IsSamePositionAs(other)) return IndexUSize < other.IndexUSize;
        if (PolygonPredicates.Approximately(other.P1.Y, other.P2.Y))
        {
            if (PolygonPredicates.Approximately(P1.Y, P2.Y)) return P1.Y < other.P1.Y;
            return PolygonPredicates.IsConvex(P1, P2, other.P1);
        }
        if (PolygonPredicates.Approximately(P1.Y, P2.Y) || P1.Y < other.P1.Y)
            return !PolygonPredicates.IsConvex(other.P1, other.P2, P1);
        return PolygonPredicates.IsConvex(P1, P2, other.P1);
    }

    public int CompareTo(ScanLineEdge? other)
    {
        if (other is null) return 1;
        return IsSamePositionAs(other) ? 0 : IsLeftOf(other) ? -1 : 1;
    }
    public bool Equals(ScanLineEdge? other) => other is not null && IsSamePositionAs(other);
    public override bool Equals(object? obj) => obj is ScanLineEdge other && Equals(other);
    public override int GetHashCode() => 0;
}

/// <summary>Reference-stable mutable edge cell, corresponding to the upstream Rc&lt;RefCell&lt;ScanLineEdge&gt;&gt;.</summary>
public sealed class EdgeVecPtr(ScanLineEdge value)
{
    public ScanLineEdge Value { get; } = value ?? throw new ArgumentNullException(nameof(value));
}

/// <summary>Sorted edge collection with duplicate suppression and lower-bound lookup.</summary>
public sealed class EdgeVec
{
    public List<EdgeVecPtr> Vec { get; } = [];
    public int Count => Vec.Count;
    public nuint Len() => (nuint)Vec.Count;
    public bool IsEmpty() => Vec.Count == 0;
    public ScanLineEdge? GetEdgeCopy(int index) => (uint)index < (uint)Vec.Count ? Copy(Vec[index].Value) : null;
    public ScanLineEdge? GetEdgeCopy(nuint index) => index < (nuint)Vec.Count ? Copy(Vec[(int)index].Value) : null;

    public EdgeVecPtr? Insert(ScanLineEdge edge)
    {
        ArgumentNullException.ThrowIfNull(edge);
        var (found, index) = Find(edge);
        if (found is not null) return null;
        var ptr = new EdgeVecPtr(edge);
        Vec.Insert(index, ptr);
        return ptr;
    }

    public void Remove(ScanLineEdge edge)
    {
        ArgumentNullException.ThrowIfNull(edge);
        var (found, _) = Find(edge);
        if (found is { } index) Vec.RemoveAt(index);
    }

    public int LowerBound(ScanLineEdge edge) => Find(edge).InsertIndex;
    public nuint LowerBoundUSize(ScanLineEdge edge) => (nuint)Find(edge).InsertIndex;

    /// <summary>Returns the matching index, if present, and otherwise the insertion point.</summary>
    public (int? FoundIndex, int InsertIndex) Find(ScanLineEdge edge)
    {
        ArgumentNullException.ThrowIfNull(edge);
        var low = 0; var high = Vec.Count;
        while (low < high)
        {
            var mid = low + (high - low) / 2;
            var compare = Vec[mid].Value.CompareTo(edge);
            if (compare < 0) low = mid + 1;
            else high = mid;
        }
        return low < Vec.Count && Vec[low].Value.CompareTo(edge) == 0 ? (low, low) : (null, low);
    }

    /// <summary>Rust usize-shaped result for source-compatible callers.</summary>
    public (nuint? FoundIndex, nuint InsertIndex) FindUSize(ScanLineEdge edge)
    {
        var (found, insertion) = Find(edge);
        return (found is { } index ? (nuint)index : null, (nuint)insertion);
    }

    private static ScanLineEdge Copy(ScanLineEdge edge) => new(edge.IndexUSize, edge.P1, edge.P2);
}

/// <summary>Public helper operations exported by VisionCortex's polygon utility module.</summary>
public static class PolygonUtilities
{
    public static bool IsAbove(PointF64 first, PointF64 second) =>
        first.Y < second.Y || PolygonPredicates.Approximately(first.Y, second.Y) && first.X < second.X;

    public static void AddDiagonal(List<MonotoneVertex> vertices, ref int numVertices,
        int index1, int index2, List<VertexType> vertexTypes, List<EdgeVecPtr?> edgePointers, List<int> helpers)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(vertexTypes);
        ArgumentNullException.ThrowIfNull(edgePointers);
        ArgumentNullException.ThrowIfNull(helpers);
        var firstCopy = numVertices++;
        var secondCopy = numVertices++;
        vertices[firstCopy].P = vertices[index1].P;
        vertices[secondCopy].P = vertices[index2].P;
        vertices[secondCopy].Next = vertices[index2].Next;
        vertices[firstCopy].Next = vertices[index1].Next;
        vertices[vertices[index2].Next].Previous = secondCopy;
        vertices[vertices[index1].Next].Previous = firstCopy;
        vertices[index1].Next = secondCopy;
        vertices[secondCopy].Previous = index1;
        vertices[index2].Next = firstCopy;
        vertices[firstCopy].Previous = index2;

        vertexTypes[firstCopy] = vertexTypes[index1];
        edgePointers[firstCopy] = edgePointers[index1];
        helpers[firstCopy] = helpers[index1];
        if (edgePointers[firstCopy] is { } firstEdge) firstEdge.Value.Index = firstCopy;
        vertexTypes[secondCopy] = vertexTypes[index2];
        edgePointers[secondCopy] = edgePointers[index2];
        helpers[secondCopy] = helpers[index2];
        if (edgePointers[secondCopy] is { } secondEdge) secondEdge.Value.Index = secondCopy;
    }

    /// <summary>Native-sized overload matching the Rust usize indices.</summary>
    public static void AddDiagonal(List<MonotoneVertex> vertices, ref nuint numVertices,
        nuint index1, nuint index2, List<VertexType> vertexTypes, List<EdgeVecPtr?> edgePointers, List<nuint> helpers)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(vertexTypes);
        ArgumentNullException.ThrowIfNull(edgePointers);
        ArgumentNullException.ThrowIfNull(helpers);

        var first = checked((int)numVertices);
        numVertices = RustArithmetic.AddNUInt(numVertices, 1);
        var second = checked((int)numVertices);
        numVertices = RustArithmetic.AddNUInt(numVertices, 1);
        var source1 = checked((int)index1);
        var source2 = checked((int)index2);
        var next1 = checked((int)vertices[source1].NextUSize);
        var next2 = checked((int)vertices[source2].NextUSize);

        vertices[first].P = vertices[source1].P;
        vertices[second].P = vertices[source2].P;
        vertices[second].NextUSize = vertices[source2].NextUSize;
        vertices[first].NextUSize = vertices[source1].NextUSize;
        vertices[next2].PreviousUSize = (nuint)second;
        vertices[next1].PreviousUSize = (nuint)first;
        vertices[source1].NextUSize = (nuint)second;
        vertices[second].PreviousUSize = (nuint)source1;
        vertices[source2].NextUSize = (nuint)first;
        vertices[first].PreviousUSize = (nuint)source2;

        vertexTypes[first] = vertexTypes[source1];
        edgePointers[first] = edgePointers[source1];
        helpers[first] = helpers[source1];
        if (edgePointers[first] is { } firstEdge) firstEdge.Value.IndexUSize = (nuint)first;
        vertexTypes[second] = vertexTypes[source2];
        edgePointers[second] = edgePointers[source2];
        helpers[second] = helpers[source2];
        if (edgePointers[second] is { } secondEdge) secondEdge.Value.IndexUSize = (nuint)second;
    }

    public static void UpdateVertexReflexity(int index, List<PartitionVertex> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        var vertex = vertices[index];
        var previous = vertices[vertex.Previous].GetInfo();
        var next = vertices[vertex.Next].GetInfo();
        vertex.Info = vertex.Info with { IsConvex = !PolygonPredicates.IsReflex(previous.Point, vertex.Info.Point, next.Point) };
    }

    public static void UpdateVertexReflexity(nuint index, List<PartitionVertex> vertices) =>
        UpdateVertexReflexity(checked((int)index), vertices);

    public static void UpdateVertex(int index, List<PartitionVertex> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        var vertex = vertices[index];
        var previous = vertices[vertex.Previous].GetInfo();
        var next = vertices[vertex.Next].GetInfo();
        var info = vertex.GetInfo();
        var convex = PolygonPredicates.IsConvex(previous.Point, info.Point, next.Point);
        var v1 = PolygonPredicates.Normalize(previous.Point - info.Point);
        var v3 = PolygonPredicates.Normalize(next.Point - info.Point);
        var angle = v1.X * v3.X + v1.Y * v3.Y;
        var isEar = convex;
        if (isEar)
        {
            foreach (var candidate in vertices)
            {
                var point = candidate.GetInfo().Point;
                if (PolygonPredicates.PointApproximately(point, info.Point) ||
                    PolygonPredicates.PointApproximately(point, previous.Point) ||
                    PolygonPredicates.PointApproximately(point, next.Point)) continue;
                if (!PolygonPredicates.IsInside(previous.Point, info.Point, next.Point, point)) continue;
                isEar = false;
                break;
            }
        }
        vertex.Info = info with { IsConvex = convex, IsEar = isEar, Angle = angle };
    }

    public static void UpdateVertex(nuint index, List<PartitionVertex> vertices) =>
        UpdateVertex(checked((int)index), vertices);
}
