using VisionCortex;

namespace VisionCortex.PolyPartition;

/// <summary>Linear-time triangulation of an already y-monotone polygon.</summary>
public static class MonotoneTriangulation
{
    public static PolygonResult<IReadOnlyList<Polygon>> Triangulate(Polygon polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        if (!polygon.IsValid) return PolygonResult<IReadOnlyList<Polygon>>.Err("Input polygon is invalid.");
        var count = polygon.PointCount;
        if (count == 3) return PolygonResult<IReadOnlyList<Polygon>>.Ok([polygon.Clone()]);
        var points = polygon.Props.Points;
        var top = 0; var bottom = 0;
        for (var i = 1; i < count; i++)
        {
            if (!IsAbove(points[i], points[bottom])) bottom = i;
            if (!IsAbove(points[top], points[i])) top = i;
        }

        for (var i = top; i != bottom;)
        {
            var next = (i + 1) % count;
            if (IsAbove(points[next], points[i])) return PolygonResult<IReadOnlyList<Polygon>>.Err("Input polygon is not monotone.");
            i = next;
        }
        for (var i = bottom; i != top;)
        {
            var next = (i + 1) % count;
            if (IsAbove(points[i], points[next])) return PolygonResult<IReadOnlyList<Polygon>>.Err("Input polygon is not monotone.");
            i = next;
        }

        var types = new sbyte[count];
        var priority = new int[count];
        priority[0] = top;
        var left = (top + 1) % count;
        var right = top == 0 ? count - 1 : top - 1;
        for (var i = 1; i < count - 1; i++)
        {
            if (left == bottom)
            {
                priority[i] = right;
                right = right == 0 ? count - 1 : right - 1;
                types[priority[i]] = -1;
            }
            else if (right == bottom)
            {
                priority[i] = left;
                left = (left + 1) % count;
                types[priority[i]] = 1;
            }
            else if (!IsAbove(points[left], points[right]))
            {
                priority[i] = right;
                right = right == 0 ? count - 1 : right - 1;
                types[priority[i]] = -1;
            }
            else
            {
                priority[i] = left;
                left = (left + 1) % count;
                types[priority[i]] = 1;
            }
        }
        priority[count - 1] = bottom;
        var stack = new int[count];
        var stackPointer = 2;
        stack[0] = priority[0];
        stack[1] = priority[1];
        var triangles = new List<Polygon>();

        for (var i = 2; i < count - 1; i++)
        {
            var vertex = priority[i];
            if (types[vertex] != types[stack[stackPointer - 1]])
            {
                for (var j = 0; j < stackPointer - 1; j++)
                {
                    triangles.Add(types[vertex] == 1
                        ? Polygon.Triangle(points[stack[j + 1]], points[stack[j]], points[vertex])
                        : Polygon.Triangle(points[stack[j]], points[stack[j + 1]], points[vertex]));
                }
                stack[0] = priority[i - 1];
                stack[1] = priority[i];
                stackPointer = 2;
            }
            else
            {
                stackPointer--;
                while (stackPointer > 0)
                {
                    if (types[vertex] == 1)
                    {
                        if (!PolygonPredicates.IsConvex(points[vertex], points[stack[stackPointer - 1]], points[stack[stackPointer]])) break;
                        triangles.Add(Polygon.Triangle(points[vertex], points[stack[stackPointer - 1]], points[stack[stackPointer]]));
                        stackPointer--;
                    }
                    else
                    {
                        if (!PolygonPredicates.IsConvex(points[vertex], points[stack[stackPointer]], points[stack[stackPointer - 1]])) break;
                        triangles.Add(Polygon.Triangle(points[vertex], points[stack[stackPointer]], points[stack[stackPointer - 1]]));
                        stackPointer--;
                    }
                }
                stack[stackPointer + 1] = vertex;
                stackPointer += 2;
            }
        }
        var last = priority[count - 1];
        for (var j = 0; j < stackPointer - 1; j++)
        {
            triangles.Add(types[stack[j + 1]] == 1
                ? Polygon.Triangle(points[stack[j]], points[stack[j + 1]], points[last])
                : Polygon.Triangle(points[stack[j + 1]], points[stack[j]], points[last]));
        }
        return PolygonResult<IReadOnlyList<Polygon>>.Ok(triangles);
    }

    private static bool IsAbove(PointF64 first, PointF64 second) =>
        first.Y < second.Y || PolygonPredicates.Approximately(first.Y, second.Y) && first.X < second.X;
}
