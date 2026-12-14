using VisionCortex;

namespace VisionCortex.PolyPartition;

/// <summary>Sweep-line decomposition into y-monotone pieces and associated triangulation entry points.</summary>
public static class MonotonePartitioning
{
    public static PolygonResult<IReadOnlyList<Polygon>> Partition(IEnumerable<Polygon> input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var polygons = input.ToArray();
        if (polygons.Any(static p => !p.IsValid))
            return PolygonResult<IReadOnlyList<Polygon>>.Err("Some input polygon is invalid!");
        var count = polygons.Sum(static p => p.PointCount);
        var capacity = checked(count * 3);
        var vertices = Enumerable.Range(0, capacity).Select(_ => new MonotoneVertex()).ToArray();
        var vertexTypes = Enumerable.Repeat(VertexType.Null, capacity).ToArray();
        var helpers = new int[capacity];
        var edgePointers = new ScanLineEdge?[capacity];
        var nextVertex = count;

        var start = 0;
        foreach (var polygon in polygons)
        {
            var end = start + polygon.PointCount - 1;
            for (var i = 0; i < polygon.PointCount; i++)
            {
                var index = start + i;
                vertices[index].Point = polygon.GetPoint(i);
                vertices[index].Previous = i == 0 ? end : index - 1;
                vertices[index].Next = i == polygon.PointCount - 1 ? start : index + 1;
            }
            start = end + 1;
        }

        var priority = Enumerable.Range(0, count).ToArray();
        Array.Sort(priority, (i, j) => ComparePriority(vertices[i].Point, vertices[j].Point, i, j));
        for (var i = 0; i < count; i++)
        {
            var vertex = vertices[i];
            var previous = vertices[vertex.Previous].Point;
            var next = vertices[vertex.Next].Point;
            if (IsAbove(previous, vertex.Point) && IsAbove(next, vertex.Point))
                vertexTypes[i] = PolygonPredicates.IsConvex(next, previous, vertex.Point) ? VertexType.Start : VertexType.Split;
            else if (IsAbove(vertex.Point, previous) && IsAbove(vertex.Point, next))
                vertexTypes[i] = PolygonPredicates.IsConvex(next, previous, vertex.Point) ? VertexType.End : VertexType.Merge;
            else vertexTypes[i] = VertexType.Regular;
        }

        var edgeTree = new EdgeVector();
        foreach (var vertexIndex in priority)
        {
            var currentIndex = vertexIndex;
            var current = vertices[currentIndex];
            switch (vertexTypes[vertexIndex])
            {
                case VertexType.Start:
                {
                    var edge = new ScanLineEdge(currentIndex, current.Point, vertices[current.Next].Point);
                    edgePointers[currentIndex] = edgeTree.Insert(edge);
                    helpers[currentIndex] = currentIndex;
                    break;
                }
                case VertexType.End:
                {
                    if (edgePointers[current.Previous] is null)
                        return PolygonResult<IReadOnlyList<Polygon>>.Err("Pointer is NULL.");
                    if (vertexTypes[helpers[current.Previous]] == VertexType.Merge)
                        AddDiagonal(vertices, ref nextVertex, vertexIndex, helpers[current.Previous], vertexTypes, edgePointers, helpers);
                    if (edgePointers[current.Previous] is { } previousEdge) edgeTree.Remove(previousEdge);
                    edgePointers[current.Previous] = null;
                    break;
                }
                case VertexType.Split:
                {
                    var pos = edgeTree.LowerBound(new ScanLineEdge(vertexIndex, current.Point, current.Point));
                    if (pos == 0) return PolygonResult<IReadOnlyList<Polygon>>.Err("edge_iter is the first in EdgeTree.");
                    var index = edgeTree.Get(pos - 1).Index;
                    AddDiagonal(vertices, ref nextVertex, vertexIndex, helpers[index], vertexTypes, edgePointers, helpers);
                    currentIndex = nextVertex - 2;
                    current = vertices[currentIndex];
                    helpers[index] = vertexIndex;
                    var edge = new ScanLineEdge(currentIndex, current.Point, vertices[current.Next].Point);
                    edgePointers[currentIndex] = edgeTree.Insert(edge);
                    helpers[currentIndex] = currentIndex;
                    break;
                }
                case VertexType.Merge:
                {
                    if (edgePointers[current.Previous] is null)
                        return PolygonResult<IReadOnlyList<Polygon>>.Err("Pointer is NULL.");
                    if (vertexTypes[helpers[current.Previous]] == VertexType.Merge)
                    {
                        AddDiagonal(vertices, ref nextVertex, vertexIndex, helpers[current.Previous], vertexTypes, edgePointers, helpers);
                        currentIndex = nextVertex - 2;
                        current = vertices[currentIndex];
                    }
                    if (edgePointers[vertices[vertexIndex].Previous] is { } previousEdge) edgeTree.Remove(previousEdge);
                    edgePointers[vertices[vertexIndex].Previous] = null;
                    var pos = edgeTree.LowerBound(new ScanLineEdge(vertexIndex, current.Point, current.Point));
                    if (pos == 0) return PolygonResult<IReadOnlyList<Polygon>>.Err("edge_iter is the first in EdgeTree.");
                    var index = edgeTree.Get(pos - 1).Index;
                    if (vertexTypes[helpers[index]] == VertexType.Merge)
                        AddDiagonal(vertices, ref nextVertex, currentIndex, helpers[index], vertexTypes, edgePointers, helpers);
                    helpers[index] = currentIndex;
                    break;
                }
                case VertexType.Regular:
                {
                    if (IsAbove(current.Point, vertices[current.Previous].Point))
                    {
                        if (edgePointers[current.Previous] is null)
                            return PolygonResult<IReadOnlyList<Polygon>>.Err("Pointer is NULL.");
                        if (vertexTypes[helpers[current.Previous]] == VertexType.Merge)
                        {
                            AddDiagonal(vertices, ref nextVertex, vertexIndex, helpers[current.Previous], vertexTypes, edgePointers, helpers);
                            currentIndex = nextVertex - 2;
                            current = vertices[currentIndex];
                        }
                        if (edgePointers[vertices[vertexIndex].Previous] is { } previousEdge) edgeTree.Remove(previousEdge);
                        var edge = new ScanLineEdge(currentIndex, current.Point, vertices[current.Next].Point);
                        edgePointers[currentIndex] = edgeTree.Insert(edge);
                        helpers[currentIndex] = vertexIndex;
                    }
                    else
                    {
                        var pos = edgeTree.LowerBound(new ScanLineEdge(vertexIndex, current.Point, current.Point));
                        if (pos == 0) return PolygonResult<IReadOnlyList<Polygon>>.Err("edge_iter is the first in EdgeTree.");
                        var index = edgeTree.Get(pos - 1).Index;
                        if (vertexTypes[helpers[index]] == VertexType.Merge)
                            AddDiagonal(vertices, ref nextVertex, vertexIndex, helpers[index], vertexTypes, edgePointers, helpers);
                        helpers[index] = vertexIndex;
                    }
                    break;
                }
                default:
                    return PolygonResult<IReadOnlyList<Polygon>>.Err("Invalid vertex type.");
            }
        }

        var pieces = new List<Polygon>();
        var used = new bool[nextVertex];
        for (var i = 0; i < nextVertex; i++)
        {
            if (used[i]) continue;
            var size = 1;
            for (var cursor = vertices[i].Next; cursor != i; cursor = vertices[cursor].Next) size++;
            var points = new PointF64[size];
            var current = i;
            for (var k = 0; k < size; k++)
            {
                points[k] = vertices[current].Point;
                used[current] = true;
                current = vertices[current].Next;
            }
            pieces.Add(Polygon.FromPointsAndIsHole(points, false));
        }
        return PolygonResult<IReadOnlyList<Polygon>>.Ok(pieces);
    }

    public static PolygonResult<IReadOnlyList<Polygon>> TriangulateAll(IEnumerable<Polygon> input)
    {
        var pieces = Partition(input);
        if (!pieces.IsOk) return PolygonResult<IReadOnlyList<Polygon>>.Err(pieces.Error!);
        var triangles = new List<Polygon>();
        foreach (var piece in pieces.Value!)
        {
            var result = MonotoneTriangulation.Triangulate(piece);
            if (!result.IsOk) return PolygonResult<IReadOnlyList<Polygon>>.Err(result.Error!);
            triangles.AddRange(result.Value!);
        }
        return PolygonResult<IReadOnlyList<Polygon>>.Ok(triangles);
    }

    private static bool IsAbove(PointF64 a, PointF64 b) =>
        a.Y < b.Y || PolygonPredicates.Approximately(a.Y, b.Y) && a.X < b.X;

    private static int ComparePriority(PointF64 a, PointF64 b, int ai, int bi)
    {
        if (!PolygonPredicates.Approximately(a.Y, b.Y))
        {
            var c = a.Y.CompareTo(b.Y);
            return c == 0 ? bi.CompareTo(ai) : -c;
        }
        var x = a.X.CompareTo(b.X);
        return x == 0 ? bi.CompareTo(ai) : -x;
    }

    private static void AddDiagonal(MonotoneVertex[] vertices, ref int count, int first, int second,
        VertexType[] types, ScanLineEdge?[] edgePointers, int[] helpers)
    {
        var newFirst = count++;
        var newSecond = count++;
        if (count > vertices.Length) throw new InvalidOperationException("Monotone partition vertex capacity exceeded.");
        vertices[newFirst].Point = vertices[first].Point;
        vertices[newSecond].Point = vertices[second].Point;
        vertices[newSecond].Next = vertices[second].Next;
        vertices[newFirst].Next = vertices[first].Next;
        vertices[vertices[second].Next].Previous = newSecond;
        vertices[vertices[first].Next].Previous = newFirst;
        vertices[first].Next = newSecond;
        vertices[newSecond].Previous = first;
        vertices[second].Next = newFirst;
        vertices[newFirst].Previous = second;
        types[newFirst] = types[first];
        edgePointers[newFirst] = edgePointers[first];
        helpers[newFirst] = helpers[first];
        if (edgePointers[newFirst] is { } edge1) edge1.Index = newFirst;
        types[newSecond] = types[second];
        edgePointers[newSecond] = edgePointers[second];
        helpers[newSecond] = helpers[second];
        if (edgePointers[newSecond] is { } edge2) edge2.Index = newSecond;
    }

    private sealed class MonotoneVertex
    {
        public PointF64 Point { get; set; }
        public int Previous { get; set; }
        public int Next { get; set; }
    }

    private sealed class ScanLineEdge(int index, PointF64 p1, PointF64 p2)
    {
        public int Index { get; set; } = index;
        public PointF64 P1 { get; } = p1;
        public PointF64 P2 { get; } = p2;
        public bool SamePosition(ScanLineEdge other) => PolygonPredicates.PointApproximately(P1, other.P1) &&
            PolygonPredicates.PointApproximately(P2, other.P2);
        public bool IsLeftOf(ScanLineEdge other)
        {
            if (SamePosition(other)) return Index < other.Index;
            if (PolygonPredicates.Approximately(other.P1.Y, other.P2.Y))
            {
                if (PolygonPredicates.Approximately(P1.Y, P2.Y)) return P1.Y < other.P1.Y;
                return PolygonPredicates.IsConvex(P1, P2, other.P1);
            }
            if (PolygonPredicates.Approximately(P1.Y, P2.Y) || P1.Y < other.P1.Y)
                return !PolygonPredicates.IsConvex(other.P1, other.P2, P1);
            return PolygonPredicates.IsConvex(P1, P2, other.P1);
        }
        public int CompareTo(ScanLineEdge other) => SamePosition(other) ? 0 : IsLeftOf(other) ? -1 : 1;
    }

    private sealed class EdgeVector
    {
        private readonly List<ScanLineEdge> _edges = [];
        public int LowerBound(ScanLineEdge edge)
        {
            var low = 0; var high = _edges.Count;
            while (low < high)
            {
                var mid = low + (high - low) / 2;
                if (_edges[mid].CompareTo(edge) < 0) low = mid + 1;
                else high = mid;
            }
            return low;
        }
        public ScanLineEdge Get(int index) => _edges[index];
        public ScanLineEdge? Insert(ScanLineEdge edge)
        {
            var index = LowerBound(edge);
            if (index < _edges.Count && _edges[index].CompareTo(edge) == 0) return null;
            _edges.Insert(index, edge);
            return edge;
        }
        public void Remove(ScanLineEdge edge)
        {
            var index = LowerBound(edge);
            if (index < _edges.Count && _edges[index].CompareTo(edge) == 0) _edges.RemoveAt(index);
        }
    }
}
