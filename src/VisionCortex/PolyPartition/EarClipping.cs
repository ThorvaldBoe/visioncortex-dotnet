using VisionCortex;

namespace VisionCortex.PolyPartition;

/// <summary>Rust Result-like wrapper for polygon algorithms with recoverable failures.</summary>
public sealed record PolygonResult<T>(T? Value, string? Error)
{
    public bool IsOk => Error is null;
    public static PolygonResult<T> Ok(T value) => new(value, null);
    public static PolygonResult<T> Err(string error) => new(default, error);
}

/// <summary>Greedy ear clipping in the pinned VisionCortex vertex selection order.</summary>
public static class EarClipping
{
    public static PolygonResult<IReadOnlyList<Polygon>> Triangulate(Polygon polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        if (!polygon.IsValid) return PolygonResult<IReadOnlyList<Polygon>>.Err("Input polygon is invalid.");
        var count = polygon.PointCount;
        if (count < 3) return PolygonResult<IReadOnlyList<Polygon>>.Err("Input polygon has less than 3 vertices");
        if (count == 3) return PolygonResult<IReadOnlyList<Polygon>>.Ok([polygon.Clone()]);

        var vertices = new PartitionVertex[count];
        for (var i = 0; i < count; i++)
        {
            vertices[i] = new()
            {
                Info = new(true, false, false, polygon.GetPoint(i), 0),
                Next = i == count - 1 ? 0 : i + 1,
                Previous = i == 0 ? count - 1 : i - 1,
            };
        }
        for (var i = 0; i < count; i++) UpdateVertex(i, vertices);

        var triangles = new List<Polygon>();
        for (var iteration = 0; iteration < count - 3; iteration++)
        {
            var ear = -1;
            for (var i = 0; i < vertices.Length; i++)
            {
                var vertex = vertices[i];
                if (!vertex.Info.IsActive || !vertex.Info.IsEar) continue;
                if (ear < 0 || vertex.Info.Angle > vertices[ear].Info.Angle) ear = i;
            }
            if (ear < 0) return PolygonResult<IReadOnlyList<Polygon>>.Err("No ear found!");
            var previous = vertices[ear].Previous;
            var next = vertices[ear].Next;
            triangles.Add(Polygon.Triangle(vertices[previous].Info.Point, vertices[ear].Info.Point, vertices[next].Info.Point));
            vertices[ear].Info = vertices[ear].Info with { IsActive = false };
            vertices[previous].Next = next;
            vertices[next].Previous = previous;
            if (iteration == count - 4) break;
            UpdateVertex(previous, vertices);
            UpdateVertex(next, vertices);
        }
        foreach (var vertex in vertices)
        {
            if (!vertex.Info.IsActive) continue;
            triangles.Add(Polygon.Triangle(vertices[vertex.Previous].Info.Point, vertex.Info.Point, vertices[vertex.Next].Info.Point));
            break;
        }
        return PolygonResult<IReadOnlyList<Polygon>>.Ok(triangles);
    }

    public static PolygonResult<IReadOnlyList<Polygon>> TriangulateAll(IEnumerable<Polygon> polygons)
    {
        ArgumentNullException.ThrowIfNull(polygons);
        var result = new List<Polygon>();
        foreach (var polygon in polygons)
        {
            var triangles = Triangulate(polygon);
            if (!triangles.IsOk) return PolygonResult<IReadOnlyList<Polygon>>.Err(triangles.Error!);
            result.AddRange(triangles.Value!);
        }
        return PolygonResult<IReadOnlyList<Polygon>>.Ok(result);
    }

    private static void UpdateVertex(int index, IReadOnlyList<PartitionVertex> vertices)
    {
        var vertex = vertices[index];
        var previous = vertices[vertex.Previous].Info;
        var next = vertices[vertex.Next].Info;
        var info = vertex.Info;
        var convex = PolygonPredicates.IsConvex(previous.Point, info.Point, next.Point);
        var v1 = PolygonPredicates.Normalize(previous.Point - info.Point);
        var v3 = PolygonPredicates.Normalize(next.Point - info.Point);
        var angle = v1.X * v3.X + v1.Y * v3.Y;
        var isEar = convex;
        if (isEar)
        {
            foreach (var other in vertices)
            {
                var point = other.Info.Point;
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
}
