namespace VisionCortex;

/// <summary>Open point-list simplifiers exported by VisionCortex's path reduction module.</summary>
public static class PathSimplificationAlgorithms
{
    public static List<PointI32> SimplifyRadialDistance(IReadOnlyList<PointI32> points, double squaredTolerance) =>
        SimplifyRadialDistanceCore(points, squaredTolerance, static (a, b) =>
        {
            var dx = RustArithmetic.SubtractI32(a.X, b.X); var dy = RustArithmetic.SubtractI32(a.Y, b.Y);
            return RustArithmetic.AddI32(RustArithmetic.MultiplyI32(dx, dx), RustArithmetic.MultiplyI32(dy, dy));
        });

    public static List<PointF64> SimplifyRadialDistance(IReadOnlyList<PointF64> points, double squaredTolerance) =>
        SimplifyRadialDistanceCore(points, squaredTolerance, static (a, b) =>
        {
            var dx = a.X - b.X; var dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        });

    public static List<PointI32> SimplifyDouglasPeucker(IReadOnlyList<PointI32> points, double squaredTolerance) =>
        SimplifyDouglasPeuckerCore(points, squaredTolerance, static (p, a, b) =>
        {
            var x = (double)a.X; var y = (double)a.Y;
            var dx = (double)b.X - x; var dy = (double)b.Y - y;
            if (dx != 0 || dy != 0)
            {
                var t = ((double)p.X - x) * dx + ((double)p.Y - y) * dy;
                t /= dx * dx + dy * dy;
                if (t > 1) { x = b.X; y = b.Y; }
                else if (t > 0) { x += dx * t; y += dy * t; }
            }
            dx = p.X - x; dy = p.Y - y;
            return dx * dx + dy * dy;
        });

    public static List<PointF64> SimplifyDouglasPeucker(IReadOnlyList<PointF64> points, double squaredTolerance) =>
        SimplifyDouglasPeuckerCore(points, squaredTolerance, static (p, a, b) =>
        {
            var x = a.X; var y = a.Y;
            var dx = b.X - x; var dy = b.Y - y;
            if (dx != 0 || dy != 0)
            {
                var t = ((p.X - x) * dx + (p.Y - y) * dy) / (dx * dx + dy * dy);
                if (t > 1) { x = b.X; y = b.Y; }
                else if (t > 0) { x += dx * t; y += dy * t; }
            }
            dx = p.X - x; dy = p.Y - y;
            return dx * dx + dy * dy;
        });

    public static List<PointI32> Reduce(IReadOnlyList<PointI32> points, double tolerance) =>
        ReduceCore(points, tolerance, SimplifyRadialDistance, SimplifyDouglasPeucker);

    public static List<PointF64> Reduce(IReadOnlyList<PointF64> points, double tolerance) =>
        ReduceCore(points, tolerance, SimplifyRadialDistance, SimplifyDouglasPeucker);

    private static List<T> SimplifyRadialDistanceCore<T>(IReadOnlyList<T> points, double squaredTolerance,
        Func<T, T, double> squaredDistance)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count <= 2) return [.. points];
        var previous = points[0];
        var result = new List<T> { previous };
        for (var i = 1; i < points.Count; i++)
        {
            var point = points[i];
            if (!(squaredDistance(point, previous) > squaredTolerance)) continue;
            result.Add(point);
            previous = point;
        }
        if (!EqualityComparer<T>.Default.Equals(previous, points[^1])) result.Add(points[^1]);
        return result;
    }

    private static List<T> SimplifyDouglasPeuckerCore<T>(IReadOnlyList<T> points, double squaredTolerance,
        Func<T, T, T, double> squaredSegmentDistance)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count == 0) throw new InvalidOperationException("Douglas-Peucker simplification requires at least one point.");
        var result = new List<T> { points[0] };
        SimplifyStep(points, 0, points.Count - 1, squaredTolerance, squaredSegmentDistance, result);
        result.Add(points[^1]);
        return result;
    }

    private static void SimplifyStep<T>(IReadOnlyList<T> points, int first, int last, double squaredTolerance,
        Func<T, T, T, double> squaredSegmentDistance, List<T> result)
    {
        var maximum = squaredTolerance;
        var index = 0;
        for (var i = first + 1; i < last; i++)
        {
            var distance = squaredSegmentDistance(points[i], points[first], points[last]);
            if (!(distance > maximum)) continue;
            index = i;
            maximum = distance;
        }
        if (maximum > squaredTolerance)
        {
            if (index - first > 1) SimplifyStep(points, first, index, squaredTolerance, squaredSegmentDistance, result);
            result.Add(points[index]);
            if (last - index > 1) SimplifyStep(points, index, last, squaredTolerance, squaredSegmentDistance, result);
        }
    }

    private static List<T> ReduceCore<T>(IReadOnlyList<T> points, double tolerance,
        Func<IReadOnlyList<T>, double, List<T>> radial,
        Func<IReadOnlyList<T>, double, List<T>> douglasPeucker)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count <= 2 || tolerance == 0) return [.. points];
        var squaredTolerance = tolerance * tolerance;
        var reducedRadially = radial(points, squaredTolerance * 0.5);
        return douglasPeucker(reducedRadially, squaredTolerance);
    }
}
