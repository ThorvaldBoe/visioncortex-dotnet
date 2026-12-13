using VisionCortex;

namespace VisionCortex.PolyPartition;

public sealed class DPState
{
    private nuint? _bestVertex;
    public bool Visible { get; set; }
    public double Weight { get; set; }
    public int? BestVertex
    {
        get => _bestVertex is { } index ? checked((int)index) : null;
        set => _bestVertex = value is { } index ? checked((nuint)index) : null;
    }
    public nuint? BestVertexUSize { get => _bestVertex; set => _bestVertex = value; }
}

public readonly record struct Diagonal
{
    public nuint Index1USize { get; }
    public nuint Index2USize { get; }
    public int Index1 => checked((int)Index1USize);
    public int Index2 => checked((int)Index2USize);
    public Diagonal(int index1,int index2) : this(checked((nuint)index1),checked((nuint)index2)) { }
    public Diagonal(nuint index1,nuint index2) => (Index1USize,Index2USize)=(index1,index2);
}

/// <summary>Minimum diagonal-length triangulation using VisionCortex's dynamic program.</summary>
public static class OptimalTriangulation
{
    public static PolygonResult<IReadOnlyList<Polygon>> Triangulate(Polygon polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        if (!polygon.IsValid) return PolygonResult<IReadOnlyList<Polygon>>.Err("Input polygon is invalid.");
        var count = polygon.PointCount;
        if (count < 3) return PolygonResult<IReadOnlyList<Polygon>>.Err("Input polygon has less than 3 vertices");
        if (count == 3) return PolygonResult<IReadOnlyList<Polygon>>.Ok([polygon.Clone()]);

        var states = new DPState[count, count];
        for (var j = 0; j < count; j++)
        for (var i = 0; i < count; i++) states[j, i] = new();

        for (var i = 0; i < count - 1; i++)
        for (var j = i + 1; j < count; j++)
        {
            var p1 = polygon.GetPoint(i);
            states[j, i].Visible = true;
            if (j == i + 1) continue;
            var p2 = polygon.GetPoint(j);
            var p3 = polygon.GetPoint(i == 0 ? count - 1 : i - 1);
            var p4 = polygon.GetPoint((i + 1) % count);
            if (!PolygonPredicates.IsInCone(p3, p1, p4, p2)) { states[j, i].Visible = false; continue; }
            p3 = polygon.GetPoint(j == 0 ? count - 1 : j - 1);
            p4 = polygon.GetPoint((j + 1) % count);
            if (!PolygonPredicates.IsInCone(p3, p2, p4, p1)) { states[j, i].Visible = false; continue; }
            for (var k = 0; k < count; k++)
            {
                if (!PolygonPredicates.Intersects(p1, p2, polygon.GetPoint(k), polygon.GetPoint((k + 1) % count))) continue;
                states[j, i].Visible = false;
                break;
            }
        }
        states[count - 1, 0].Visible = true;

        for (var gap = 2; gap < count; gap++)
        for (var i = 0; i < count - gap; i++)
        {
            var j = i + gap;
            if (!states[j, i].Visible) continue;
            var bestVertex = -1;
            var minWeight = double.MaxValue;
            for (var k = i + 1; k < j; k++)
            {
                if (!states[k, i].Visible || !states[j, k].Visible) continue;
                var d1 = k <= i + 1 ? 0 : PolygonPredicates.Distance(polygon.GetPoint(i), polygon.GetPoint(k));
                var d2 = j <= k + 1 ? 0 : PolygonPredicates.Distance(polygon.GetPoint(k), polygon.GetPoint(j));
                var weight = states[k, i].Weight + states[j, k].Weight + d1 + d2;
                if (bestVertex < 0 || weight < minWeight) { bestVertex = k; minWeight = weight; }
            }
            if (bestVertex < 0) return PolygonResult<IReadOnlyList<Polygon>>.Err("No best vertex found");
            states[j, i].BestVertex = bestVertex;
            states[j, i].Weight = minWeight;
        }

        var triangles = new List<Polygon>();
        var diagonals = new Queue<Diagonal>();
        diagonals.Enqueue(new(0, count - 1));
        while (diagonals.Count > 0)
        {
            var diagonal = diagonals.Dequeue();
            var best = states[diagonal.Index2, diagonal.Index1].BestVertex;
            if (best is null) return PolygonResult<IReadOnlyList<Polygon>>.Err("No best vertex found in diagonal stage");
            triangles.Add(Polygon.Triangle(polygon.GetPoint(diagonal.Index1), polygon.GetPoint(best.Value), polygon.GetPoint(diagonal.Index2)));
            if (best.Value > diagonal.Index1 + 1) diagonals.Enqueue(new(diagonal.Index1, best.Value));
            if (diagonal.Index2 > best.Value + 1) diagonals.Enqueue(new(best.Value, diagonal.Index2));
        }
        return PolygonResult<IReadOnlyList<Polygon>>.Ok(triangles);
    }

    public static PolygonResult<IReadOnlyList<Polygon>> TriangulateAll(IEnumerable<Polygon> polygons)
    {
        ArgumentNullException.ThrowIfNull(polygons);
        var triangles = new List<Polygon>();
        foreach (var polygon in polygons)
        {
            if (polygon.IsHole) return PolygonResult<IReadOnlyList<Polygon>>.Err("Input polygon cannot be a hole in optimal dp!");
            var result = Triangulate(polygon);
            if (!result.IsOk) return PolygonResult<IReadOnlyList<Polygon>>.Err(result.Error!);
            triangles.AddRange(result.Value!);
        }
        return PolygonResult<IReadOnlyList<Polygon>>.Ok(triangles);
    }
}
