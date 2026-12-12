namespace VisionCortex;

/// <summary>Pixel-contour simplification operations from VisionCortex 0.9.3.</summary>
public static class PathSimplify
{
    /// <summary>Returns a copy of a closed contour after removing one-pixel staircases.</summary>
    public static PathI32 RemoveStaircase(PathI32 path, bool clockwise)
    {
        ArgumentNullException.ThrowIfNull(path);
        var points = path.Path;
        var result = new PathI32();
        if (points.Count == 0) return result;

        static long SegmentLength(PointI32 a, PointI32 b) =>
            Math.Abs((long)a.X - b.X) + Math.Abs((long)a.Y - b.Y);

        static long SignedArea(PointI32 a, PointI32 b, PointI32 c) =>
            ((long)b.X - a.X) * ((long)c.Y - a.Y) - ((long)b.Y - a.Y) * ((long)c.X - a.X);

        for (var i = 0; i < points.Count; i++)
        {
            var j = (i + 1) % points.Count;
            var h = i > 0 ? i - 1 : points.Count - 1;
            var keep = i == 0 || i == points.Count - 1 ||
                       SegmentLength(points[i], points[h]) != 1 && SegmentLength(points[i], points[j]) != 1;
            if (!keep)
            {
                var area = SignedArea(points[h], points[i], points[j]);
                keep = area != 0 && (area > 0) == clockwise;
            }
            if (keep) result.Add(points[i]);
        }
        return result;
    }

    /// <summary>Reduces path segments while bounding the maximum triangle-area penalty.</summary>
    public static PathI32 LimitPenalties(PathI32 path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var points = path.Path;
        var result = new PathI32();
        if (points.Count == 0) return result;

        static double EvaluatePenalty(PointI32 a, PointI32 b, PointI32 c)
        {
            var dx = (double)a.X - b.X; var dy = (double)a.Y - b.Y;
            var l1 = Math.Sqrt(dx * dx + dy * dy);
            dx = (double)b.X - c.X; dy = (double)b.Y - c.Y;
            var l2 = Math.Sqrt(dx * dx + dy * dy);
            dx = (double)c.X - a.X; dy = (double)c.Y - a.Y;
            var l3 = Math.Sqrt(dx * dx + dy * dy);
            var semiperimeter = (l1 + l2 + l3) / 2.0;
            var area = Math.Sqrt(semiperimeter * (semiperimeter - l1) *
                                 (semiperimeter - l2) * (semiperimeter - l3));
            return area * area / l3;
        }

        const double tolerance = 1.0;
        var last = 0;
        for (var i = 0; i < points.Count; i++)
        {
            if (i == 0)
            {
                result.Add(points[i]);
            }
            else if (i == last + 1)
            {
                continue;
            }
            else
            {
                var maxPenalty = 0.0;
                for (var j = last + 1; j < i; j++)
                    maxPenalty = Math.Max(maxPenalty, EvaluatePenalty(points[last], points[j], points[i]));
                if (maxPenalty >= tolerance)
                {
                    last = i - 1;
                    result.Add(points[i - 1]);
                }
            }
            if (i == points.Count - 1) result.Add(points[i]);
        }
        return result;
    }
}
